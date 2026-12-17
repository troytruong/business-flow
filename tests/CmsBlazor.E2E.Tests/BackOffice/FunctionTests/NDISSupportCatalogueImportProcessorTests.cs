using System.Text;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.E2E.Tests.Infrastructure;
using CmsBlazor.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.E2E.Tests.BackOffice.FunctionTests;

// Calls NDISSupportCatalogueImportProcessor.ProcessAsync directly, in-process, against a real
// Postgres database -- no HTTP, no Hangfire dispatch (NDISSupportCatalogueImportsControllerTests
// covers that full path). This isolates the processor's own EF Core/batched-upsert behavior,
// which is exactly where the FK-ordering bug this suite caught actually lived.
[Collection("FunctionTest")]
public sealed class NDISSupportCatalogueImportProcessorTests
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly FunctionTestFixture _fx;

    public NDISSupportCatalogueImportProcessorTests(FunctionTestFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task ProcessAsync_with_the_real_ndis_catalogue_xlsx_completes_and_imports_all_current_support_items()
    {
        var fileBytes = await File.ReadAllBytesAsync(Path.Combine(_fx.RepoRoot, "tests", "NDIS-Support-Catalogue-2024-25-v1.2.xlsx"));
        var importId = await CreatePendingImportAsync("NDIS-Support-Catalogue-2024-25-v1.2.xlsx", XlsxContentType, fileBytes);

        using (var scope = _fx.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<NDISSupportCatalogueImportProcessor>();
            await processor.ProcessAsync(importId);
        }

        using (var scope = _fx.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();
            var import = await unitOfWork.NDISSupportCatalogueImportRepository.Query.SingleAsync(i => i.Id == importId);

            Assert.Equal(NDISSupportCatalogueImportStatus.Completed, import.Status);
            Assert.Equal(622, import.TotalRowCount);
            Assert.Equal(622, import.SucceededRowCount);
            Assert.Equal(0, import.FailedRowCount);
            Assert.Null(import.ErrorMessage);

            // Confirms the FK relationships actually landed correctly, not just that
            // SaveChanges didn't throw -- the failure mode this test would have caught was a
            // silently-orphaned FK on a row that looked "successful" until read back.
            var item = await unitOfWork.NDISSupportItemRepository.Query.SingleAsync(i => i.SupportItemNumber == "01_002_0107_1_1");
            Assert.Equal("Assistance With Self-Care Activities - Standard - Weekday Night", item.SupportItemName);

            var group = await unitOfWork.NDISRegistrationGroupRepository.Query.SingleAsync(g => g.Id == item.NDISRegistrationGroupId);
            Assert.Equal("0107", group.RegistrationGroupNumber);

            var category = await unitOfWork.NDISSupportCategoryRepository.Query.SingleAsync(c => c.Id == item.NDISSupportCategoryId);
            Assert.Equal(1, category.SupportCategoryNumber);

            // Populated from the NDISSupportBudgetTypeCategory master-data mapping (seeded via
            // SeedNDISSupportBudgetTypes), not read from the XLSX -- category 1 maps to Core per
            // support-budget.csv.
            Assert.Equal(NDISSupportBudgetType.Core, category.SupportBudgetCode);

            // 620, not 622 -- the real workbook has two "Support Item Number" cells
            // ("05_120000115_0105_1_2 " and "05_121221811_0109_1_2 ") with a trailing space that
            // SupportCatalogueFileReader's cell-to-string conversion trims, making each collide
            // with its space-free twin elsewhere in the sheet. Upserting the second row of each
            // pair onto the same entity (rather than erroring or creating a duplicate) is correct
            // natural-key behavior given real, slightly-dirty NDIS data -- confirmed directly
            // against this exact file, not assumed.
            Assert.Equal(620, await unitOfWork.NDISSupportItemRepository.Query.CountAsync());
        }
    }

    [Fact]
    public async Task ProcessAsync_upserts_correctly_when_two_new_rows_in_the_same_batch_share_a_registration_group_and_category()
    {
        // Regression test for the exact bug this suite caught: within ONE batch/transaction, a
        // row referencing a NDISRegistrationGroup/NDISSupportCategory that an EARLIER row in the same
        // batch just created (still EF-tracked as Added, not yet saved) used to flip that
        // brand-new, not-yet-inserted entity to Modified (an explicit repository call used to
        // force this unconditionally), so it was never actually inserted -- the second row's
        // NDISSupportItem then failed FK_NDISSupportItems_..._NDISRegistrationGroupId against a row that
        // didn't exist. Upsert code now just mutates the tracked entity's properties and leaves
        // SaveChanges' own automatic change detection to work out Added-stays-Added vs.
        // Unchanged-becomes-Modified, which sidesteps the whole bug class rather than guarding
        // against one specific trigger of it. Two rows sharing one natural key is the minimal
        // reproduction; the real-catalogue test above exercises it at full (~600-row) scale.
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var groupNumber = $"RG{suffix}";
        var categoryNumber = Random.Shared.Next(80_000_000, 89_999_999);
        var itemNumberA = $"DIRECT_A_{suffix}";
        var itemNumberB = $"DIRECT_B_{suffix}";

        var csv =
            "Support Item Number,Support Item Name,Registration Group Number,Registration Group Name,Support Category Number,Support Category Name,Support Category Name (PACE),Unit,Quote,Start date,End Date,Type,ACT,NSW,NT,QLD,SA,TAS,VIC,WA,Remote,Very Remote\n" +
            $"{itemNumberA},Direct Test Item A,{groupNumber},Direct Test Group,{categoryNumber},Direct Test Category,Direct Test Category,H,No,20240701,20250630,Standard,50.00,,,,,,,,,\n" +
            $"{itemNumberB},Direct Test Item B,{groupNumber},Direct Test Group,{categoryNumber},Direct Test Category,Direct Test Category,H,No,20240701,20250630,Standard,55.00,,,,,,,,,\n";

        var importId = await CreatePendingImportAsync("direct-regression-test.csv", "text/csv", Encoding.UTF8.GetBytes(csv));

        using (var scope = _fx.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<NDISSupportCatalogueImportProcessor>();
            await processor.ProcessAsync(importId);
        }

        try
        {
            using var scope = _fx.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();
            var import = await unitOfWork.NDISSupportCatalogueImportRepository.Query.SingleAsync(i => i.Id == importId);

            Assert.Equal(NDISSupportCatalogueImportStatus.Completed, import.Status);
            Assert.Equal(2, import.TotalRowCount);
            Assert.Equal(2, import.SucceededRowCount);
            Assert.Equal(0, import.FailedRowCount);

            var itemA = await unitOfWork.NDISSupportItemRepository.Query.SingleAsync(i => i.SupportItemNumber == itemNumberA);
            var itemB = await unitOfWork.NDISSupportItemRepository.Query.SingleAsync(i => i.SupportItemNumber == itemNumberB);
            Assert.Equal(itemA.NDISRegistrationGroupId, itemB.NDISRegistrationGroupId);
            Assert.Equal(itemA.NDISSupportCategoryId, itemB.NDISSupportCategoryId);

            var group = await unitOfWork.NDISRegistrationGroupRepository.Query.SingleAsync(g => g.Id == itemA.NDISRegistrationGroupId);
            Assert.Equal(groupNumber, group.RegistrationGroupNumber);

            var category = await unitOfWork.NDISSupportCategoryRepository.Query.SingleAsync(c => c.Id == itemA.NDISSupportCategoryId);
            Assert.Equal(categoryNumber, category.SupportCategoryNumber);
        }
        finally
        {
            // FunctionTestFixture's Postgres is shared across every fact in the "FunctionTest"
            // collection -- left uncleaned, these 2 items would inflate the real-catalogue test's
            // above's own blind NDISSupportItemRepository.Query.CountAsync() by however many stray
            // rows accumulate, whichever fact happens to run first.
            using var scope = _fx.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();
            var strayItems = await unitOfWork.NDISSupportItemRepository.Query
                .Where(i => i.SupportItemNumber == itemNumberA || i.SupportItemNumber == itemNumberB)
                .ToListAsync();

            if (strayItems.Count > 0)
            {
                await unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
                {
                    foreach (var strayItem in strayItems)
                    {
                        await uow.NDISSupportItemRepository.RemoveAsync(strayItem);
                    }
                    await uow.SaveChangesAsync(ct);
                });
            }
        }
    }

    // Regression guard on SeedNDISSupportBudgetTypes' embedded SQL (create_ndis_support_budget_types.sql)
    // -- this master data is seeded once via migration, not created by any test, so this just
    // confirms it landed correctly rather than exercising the import processor at all.
    [Fact]
    public async Task NDISSupportBudgetType_master_data_is_seeded_via_migration()
    {
        using var scope = _fx.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();

        var types = await unitOfWork.NDISSupportBudgetTypeRepository.Query.ToListAsync();
        Assert.Equal(4, types.Count);
        Assert.Contains(types, t => t.Code == NDISSupportBudgetType.Core && t.Name == "Core");
        Assert.Contains(types, t => t.Code == NDISSupportBudgetType.CapacityBuilding && t.Name == "Capacity Building");
        Assert.Contains(types, t => t.Code == NDISSupportBudgetType.Capital && t.Name == "Capital");
        Assert.Contains(types, t => t.Code == NDISSupportBudgetType.Recurring && t.Name == "Recurring");

        var mappings = await unitOfWork.NDISSupportBudgetTypeCategoryRepository.Query.ToListAsync();
        Assert.Equal(21, mappings.Count);

        // Spot-check a few pairs from support-budget.csv rather than asserting all 21.
        Assert.Contains(mappings, m => m.SupportBudgetCode == NDISSupportBudgetType.Core && m.SupportCategoryNumber == 1);
        Assert.Contains(mappings, m => m.SupportBudgetCode == NDISSupportBudgetType.CapacityBuilding && m.SupportCategoryNumber == 20);
        Assert.Contains(mappings, m => m.SupportBudgetCode == NDISSupportBudgetType.Capital && m.SupportCategoryNumber == 5);
        Assert.Contains(mappings, m => m.SupportBudgetCode == NDISSupportBudgetType.Recurring && m.SupportCategoryNumber == 18);
    }

    private async Task<Guid> CreatePendingImportAsync(string fileName, string contentType, byte[] fileBytes)
    {
        var blobName = $"{Guid.NewGuid()}{Path.GetExtension(fileName)}";

        using var scope = _fx.CreateScope();
        var fileStorageService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
        using (var content = new MemoryStream(fileBytes))
        {
            await fileStorageService.UploadAsync(blobName, content, contentType);
        }

        var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();
        var import = new NDISSupportCatalogueImportEntity
        {
            FileName = fileName,
            ContentType = contentType,
            BlobName = blobName,
        };
        await unitOfWork.NDISSupportCatalogueImportRepository.AddAsync(import);
        await unitOfWork.SaveChangesAsync();
        return import.Id;
    }
}
