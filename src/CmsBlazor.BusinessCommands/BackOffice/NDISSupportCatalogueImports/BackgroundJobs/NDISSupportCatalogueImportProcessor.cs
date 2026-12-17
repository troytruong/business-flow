using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs.Parsing;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs;

// Enqueued by UploadNDISSupportCatalogueImportCommandHandler via
// IBackgroundJobClient.Enqueue<NDISSupportCatalogueImportProcessor>(p => p.ProcessAsync(importId)).
// No CancellationToken parameter — Hangfire has no native support for a plain
// System.Threading.CancellationToken in a job method signature (only its own IJobCancellationToken).
//
// Registered directly in Program.cs (services.AddScoped<NDISSupportCatalogueImportProcessor>()) so
// Hangfire's AspNetCoreJobActivator can resolve it and its constructor dependencies from DI.
public sealed class NDISSupportCatalogueImportProcessor
{
    // Only the "Current Support Items" sheet layout is supported — Legacy items are out of scope
    // for this importer, matching the one-off migration this feature supersedes.
    private const int MaxSummarizedRowErrors = 20;
    private const int MaxErrorMessageLength = 4000;

    // Each batch of this many rows commits in its own transaction, so a failure partway through a
    // large import doesn't undo batches that already committed, and no single transaction holds
    // locks for the whole import. Trade-off: the import is no longer all-or-nothing — see UpsertAsync.
    private const int SaveChangesBatchSize = 50;

    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<NDISSupportCatalogueImportProcessor> _logger;

    public NDISSupportCatalogueImportProcessor(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IFileStorageService fileStorageService,
        ILogger<NDISSupportCatalogueImportProcessor> logger)
    {
        _unitOfWork = unitOfWork;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid importId)
    {
        var import = await _unitOfWork.NDISSupportCatalogueImportRepository.Query
            .FirstOrDefaultAsync(i => i.Id == importId);
        if (import == null)
        {
            _logger.LogError("NDISSupportCatalogueImportEntity {ImportId} not found; nothing to process.", importId);
            return;
        }

        import.Status = NDISSupportCatalogueImportStatus.Processing;
        import.StartedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();

        try
        {
            var content = await _fileStorageService.DownloadAsync(import.BlobName);
            if (content == null)
            {
                await FailAsync(import, "The uploaded file could not be found in storage.");
                return;
            }

            IReadOnlyList<IReadOnlyDictionary<string, string>> rawRows;
            await using (content)
            {
                rawRows = SupportCatalogueFileReader.ReadRows(content, import.FileName);
            }

            if (rawRows.Count == 0)
            {
                await FailAsync(import, "The file contains no data rows.");
                return;
            }

            var headerError = SupportCatalogueRowMapper.ValidateHeaders(rawRows[0]);
            if (headerError != null)
            {
                await FailAsync(import, headerError);
                return;
            }

            var parsedRows = new List<ParsedNDISSupportItemRow>();
            var rowErrors = new List<string>();
            for (var i = 0; i < rawRows.Count; i++)
            {
                var (parsed, error) = SupportCatalogueRowMapper.Map(rawRows[i]);
                if (error != null)
                {
                    // +2: 1-based row numbers, plus the header row.
                    rowErrors.Add($"Row {i + 2}: {error}");
                    continue;
                }

                parsedRows.Add(parsed);
            }

            if (parsedRows.Count == 0)
            {
                await FailAsync(import, "No rows could be parsed. " + SummarizeErrors(rowErrors));
                return;
            }

            import.TotalRowCount = rawRows.Count;
            await UpsertAsync(import, parsedRows);

            import.Status = NDISSupportCatalogueImportStatus.Completed;
            import.FailedRowCount = rowErrors.Count;
            import.ErrorMessage = rowErrors.Count > 0 ? SummarizeErrors(rowErrors) : null;
            import.CompletedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while processing NDISSupportCatalogueImportEntity {ImportId}.", importId);
            await FailAsync(import, ex.Message);
        }
    }

    private async Task FailAsync(NDISSupportCatalogueImportEntity import, string errorMessage)
    {
        import.Status = NDISSupportCatalogueImportStatus.Failed;
        import.ErrorMessage = Truncate(import.SucceededRowCount > 0
            ? $"Partially completed ({import.SucceededRowCount} of {import.TotalRowCount} row(s) committed before failure): {errorMessage}"
            : errorMessage);
        import.CompletedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();
    }

    // Upserts by natural key: SupportCategoryNumber, RegistrationGroupNumber, SupportItemNumber,
    // and (NDISSupportItemId, Jurisdiction) for prices — matching each entity's unique index. All
    // existing rows are preloaded into memory first (bounded by the catalogue's real size — ~600
    // items, ~35 groups, ~15 categories, ~6,000 prices) to avoid a query per row.
    //
    // Each SaveChangesBatchSize-row batch commits in its OWN transaction — deliberately NOT one
    // transaction for the whole import. A failure partway through a large import only rolls back
    // its own in-flight batch; batches that already committed stay committed, and no single
    // transaction holds locks for the whole import's duration. The cost: the import is no longer
    // atomic end-to-end — a failure can leave a partially-imported catalogue, which is why
    // import.SucceededRowCount is updated (in the SAME transaction as the batch's data) after every
    // batch, so FailAsync can report exactly how far it got rather than an all-or-nothing outcome.
    // The change tracker is deliberately NOT cleared between batches — the category/group/item/
    // price dictionaries hold live references to tracked entities reused across the whole loop
    // (e.g. two rows sharing a NDISRegistrationGroup), and clearing would detach them, silently
    // dropping any further mutations to that same instance in a later batch.
    private async Task UpsertAsync(NDISSupportCatalogueImportEntity import, IReadOnlyList<ParsedNDISSupportItemRow> rows)
    {
        // Fixed 21-row master data (see NDISSupportBudgetTypeCategoryEntity) -- loaded once, not
        // per batch like the dictionaries below, since it doesn't grow with catalogue size and
        // never changes during an import.
        var budgetCodesByCategoryNumber = await _unitOfWork.NDISSupportBudgetTypeCategoryRepository
            .Query
            .AsNoTracking()
            .ToDictionaryAsync(m => m.SupportCategoryNumber, m => m.SupportBudgetCode);

        var succeeded = 0;
        foreach (var batch in rows.Chunk(SaveChangesBatchSize))
        {
            var uniqueCategoryNumbers = batch.Select(r => r.SupportCategoryNumber).Distinct();
            var uniqueRegistrationGroupNumbers = batch.Select(r => r.RegistrationGroupNumber).Distinct();
            var uniqueSupportItemNumbers = batch.Select(r => r.SupportItemNumber).Distinct();

            var categories = await _unitOfWork.NDISSupportCategoryRepository
                .Query
                .Where(c => uniqueCategoryNumbers.Contains(c.SupportCategoryNumber))
                .ToDictionaryAsync(c => c.SupportCategoryNumber);
            var ndisRegistrationGroups = await _unitOfWork.NDISRegistrationGroupRepository
                .Query
                .Where(g => uniqueRegistrationGroupNumbers.Contains(g.RegistrationGroupNumber))
                .ToDictionaryAsync(g => g.RegistrationGroupNumber);
            var ndisSupportItems = await _unitOfWork.NDISSupportItemRepository
                .Query
                .Where(i => uniqueSupportItemNumbers.Contains(i.SupportItemNumber))
                .ToDictionaryAsync(i => i.SupportItemNumber);
            var pricesByItem = await _unitOfWork.NDISSupportItemPriceRepository
                .Query
                .Where(p => uniqueSupportItemNumbers.Contains(p.NDISSupportItem.SupportItemNumber))
                .GroupBy(p => p.NDISSupportItemId)
                .ToDictionaryAsync(g => g.Key, g => g.ToDictionary(p => p.Jurisdiction));
            

            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                foreach (var row in batch)
                {
                    var category = await UpsertCategoryAsync(uow, categories, row, budgetCodesByCategoryNumber);
                    var group = await UpsertNDISRegistrationGroupAsync(uow, ndisRegistrationGroups, row);
                    var item = await UpsertNDISSupportItemAsync(uow, ndisSupportItems, row, category.Id, group.Id);
                    await UpsertPricesAsync(uow, pricesByItem, item.Id, row.Prices);
                }

                succeeded += batch.Length;
                import.SucceededRowCount = succeeded;

                await uow.SaveChangesAsync(ct);
            });
        }
    }

    private static async Task<NDISSupportCategoryEntity> UpsertCategoryAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow,
        Dictionary<int, NDISSupportCategoryEntity> categories,
        ParsedNDISSupportItemRow row,
        Dictionary<int, NDISSupportBudgetType> budgetCodesByCategoryNumber)
    {
        // Falls back to null for a category number the master-data mapping doesn't cover (an
        // unmapped/future NDIS category) rather than failing the import.
        var budgetCode = budgetCodesByCategoryNumber.TryGetValue(row.SupportCategoryNumber, out var code)
            ? code
            : (NDISSupportBudgetType?)null;

        if (categories.TryGetValue(row.SupportCategoryNumber, out var category))
        {
            category.SupportCategoryName = row.SupportCategoryName;
            category.SupportCategoryNamePace = row.SupportCategoryNamePace;
            category.SupportBudgetCode = budgetCode;
            return category;
        }

        category = new NDISSupportCategoryEntity
        {
            SupportCategoryNumber = row.SupportCategoryNumber,
            SupportCategoryName = row.SupportCategoryName,
            SupportCategoryNamePace = row.SupportCategoryNamePace,
            SupportBudgetCode = budgetCode
        };
        await uow.NDISSupportCategoryRepository.AddAsync(category);
        categories[row.SupportCategoryNumber] = category;
        return category;
    }

    private static async Task<NDISRegistrationGroupEntity> UpsertNDISRegistrationGroupAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow,
        Dictionary<string, NDISRegistrationGroupEntity> ndisRegistrationGroups,
        ParsedNDISSupportItemRow row)
    {
        if (ndisRegistrationGroups.TryGetValue(row.RegistrationGroupNumber, out var group))
        {
            group.RegistrationGroupName = row.RegistrationGroupName;
            return group;
        }

        group = new NDISRegistrationGroupEntity
        {
            RegistrationGroupNumber = row.RegistrationGroupNumber,
            RegistrationGroupName = row.RegistrationGroupName
        };
        await uow.NDISRegistrationGroupRepository.AddAsync(group);
        ndisRegistrationGroups[row.RegistrationGroupNumber] = group;
        return group;
    }

    private static async Task<NDISSupportItemEntity> UpsertNDISSupportItemAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow,
        Dictionary<string, NDISSupportItemEntity> ndisSupportItems,
        ParsedNDISSupportItemRow row,
        Guid ndisSupportCategoryId,
        Guid ndisRegistrationGroupId)
    {
        var isNew = !ndisSupportItems.TryGetValue(row.SupportItemNumber, out var item);
        item ??= new NDISSupportItemEntity { SupportItemNumber = row.SupportItemNumber };

        item.SupportItemName = row.SupportItemName;
        item.NDISRegistrationGroupId = ndisRegistrationGroupId;
        item.NDISSupportCategoryId = ndisSupportCategoryId;
        item.Unit = row.Unit;
        item.RequiresQuote = row.RequiresQuote;
        item.StartDate = row.StartDate;
        item.EndDate = row.EndDate;
        item.Type = row.Type;
        item.CatalogueStatus = NDISSupportCatalogueStatus.Current;
        item.NonFaceToFaceProvision = row.NonFaceToFaceProvision;
        item.ProviderTravel = row.ProviderTravel;
        item.ShortNoticeCancellations = row.ShortNoticeCancellations;
        item.NdiaRequestedReports = row.NdiaRequestedReports;
        item.IrregularSilSupports = row.IrregularSilSupports;

        if (isNew)
        {
            await uow.NDISSupportItemRepository.AddAsync(item);
            ndisSupportItems[row.SupportItemNumber] = item;
        }

        return item;
    }

    private static async Task UpsertPricesAsync(
        ICmsUnitOfWork<BackOfficeIdentityEntity> uow,
        Dictionary<Guid, Dictionary<NDISSupportJurisdiction, NDISSupportItemPriceEntity>> pricesByItem,
        Guid ndisSupportItemId,
        IReadOnlyDictionary<NDISSupportJurisdiction, decimal?> prices)
    {
        if (!pricesByItem.TryGetValue(ndisSupportItemId, out var pricesForItem))
        {
            pricesForItem = new Dictionary<NDISSupportJurisdiction, NDISSupportItemPriceEntity>();
            pricesByItem[ndisSupportItemId] = pricesForItem;
        }

        foreach (var (jurisdiction, priceLimit) in prices)
        {
            if (pricesForItem.TryGetValue(jurisdiction, out var price))
            {
                price.PriceLimit = priceLimit;
                continue;
            }

            price = new NDISSupportItemPriceEntity
            {
                NDISSupportItemId = ndisSupportItemId,
                Jurisdiction = jurisdiction,
                PriceLimit = priceLimit
            };
            await uow.NDISSupportItemPriceRepository.AddAsync(price);
            pricesForItem[jurisdiction] = price;
        }
    }

    private static string SummarizeErrors(IReadOnlyList<string> errors)
    {
        var summary = string.Join("; ", errors.Take(MaxSummarizedRowErrors));
        if (errors.Count > MaxSummarizedRowErrors)
        {
            summary += $"; and {errors.Count - MaxSummarizedRowErrors} more error(s).";
        }

        return Truncate(summary);
    }

    private static string Truncate(string value)
        => value.Length > MaxErrorMessageLength ? value[..MaxErrorMessageLength] : value;
}
