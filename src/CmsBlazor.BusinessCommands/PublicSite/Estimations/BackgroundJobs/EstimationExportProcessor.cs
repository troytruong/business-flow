using CmsBlazor.BusinessCommands.PublicSite.Estimations.Templates;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Integration.PuppeteerPdf.Interfaces;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.SignalR.Models;
using CmsBlazor.Storage.Interfaces;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;

// Enqueued by ExportEstimationCommandHandler via
// IBackgroundJobClient.Enqueue<EstimationExportProcessor>(p => p.ProcessAsync(exportId)).
// No CancellationToken parameter -- Hangfire has no native support for a plain
// System.Threading.CancellationToken in a job method signature (only its own IJobCancellationToken).
//
// [Queue] pins this job (and only this job) to its own Hangfire queue -- PublicSite.WebApi's
// AddHangfireServer() only listens on "estimation-export", and BackOffice.WebApi's server only
// listens on "default" (its unconfigured default), even though both point at the same Postgres
// job storage. Without this split, either server could dequeue the other's job type and fail to
// resolve its constructor dependencies from DI (this processor needs
// ICmsUnitOfWork<ConsumerIdentityEntity>, which BackOffice.WebApi never registers).
//
// Registered directly in PublicSite.WebApi's Program.cs (services.AddScoped<EstimationExportProcessor>())
// so Hangfire's AspNetCoreJobActivator can resolve it and its constructor dependencies from DI.
[Queue("estimation-export")]
public sealed class EstimationExportProcessor
{
    private const int MaxErrorMessageLength = 4000;

    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IHtmlToPdfRenderer _htmlToPdfRenderer;
    private readonly IFileStorageService _fileStorageService;
    private readonly IEstimationExportNotifier _notifier;
    private readonly ILogger<EstimationExportProcessor> _logger;

    public EstimationExportProcessor(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IHtmlToPdfRenderer htmlToPdfRenderer,
        IFileStorageService fileStorageService,
        IEstimationExportNotifier notifier,
        ILogger<EstimationExportProcessor> logger)
    {
        _unitOfWork = unitOfWork;
        _htmlToPdfRenderer = htmlToPdfRenderer;
        _fileStorageService = fileStorageService;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid exportId)
    {
        var export = await _unitOfWork.EstimationExportRepository.Query
            .FirstOrDefaultAsync(e => e.Id == exportId);
        if (export == null)
        {
            _logger.LogError("EstimationExportEntity {ExportId} not found; nothing to process.", exportId);
            return;
        }

        export.Status = EstimationExportStatus.Processing;
        export.StartedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();

        // Declared outside the try so the catch block can still notify the right consumer even if
        // the failure happened after the estimation was loaded (e.g. PDF rendering/upload threw).
        EstimationEntity estimation = null;
        try
        {
            estimation = await _unitOfWork.EstimationRepository.Query
                .AsNoTracking()
                .Include(e => e.EstimationSupportItemPrices)
                .FirstOrDefaultAsync(e => e.Id == export.EstimationId);
            if (estimation == null)
            {
                // No consumer to notify -- the estimation is gone (soft-deleted or otherwise),
                // so there's nobody left with a circuit subscribed to this export's updates.
                // MyEstimates.razor's existing click-to-recheck path is the fallback for this rare
                // race (export requested, then the estimation deleted before the job ran).
                await FailAsync(export, "The estimation for this export no longer exists.", consumerId: null);
                return;
            }

            var itemNumbers = estimation.EstimationSupportItemPrices
                .Select(l => l.SupportItemNumber)
                .Distinct()
                .ToList();

            var items = await _unitOfWork.NDISSupportItemRepository.Query
                .AsNoTracking()
                .Include(i => i.NDISSupportCategory)
                    .ThenInclude(c => c.NDISSupportBudgetType)
                .Where(i => itemNumbers.Contains(i.SupportItemNumber))
                .ToListAsync();

            var itemNumberToCategoryInfo = items.ToDictionary(
                i => i.SupportItemNumber,
                i => (
                    CategoryNamePace: i.NDISSupportCategory.SupportCategoryNamePace,
                    BudgetTypeName: string.IsNullOrEmpty(i.NDISSupportCategory.NDISSupportBudgetType?.Name) ? "Other" : i.NDISSupportCategory.NDISSupportBudgetType.Name));
            var itemNumberToItemName = items.ToDictionary(i => i.SupportItemNumber, i => i.SupportItemName);

            var html = EstimationExportHtmlRenderer.Render(estimation, itemNumberToCategoryInfo, itemNumberToItemName);
            var pdfBytes = await _htmlToPdfRenderer.RenderAsync(html);

            // Empty on first-ever generation; a stale PDF's blob name when this run is a
            // RegenerateEstimationExportCommand-triggered re-processing of the same row -- captured
            // before it's overwritten below, so it can be cleaned up once the new one is uploaded.
            var previousBlobName = export.BlobName;

            // Opaque storage key -- never derived from any user-supplied value. Uploaded BEFORE
            // the completed status is persisted, same ordering/rationale as UploadFileCommandHandler.
            var blobName = $"{Guid.NewGuid()}.pdf";
            await using (var stream = new MemoryStream(pdfBytes))
            {
                await _fileStorageService.UploadAsync(blobName, stream, "application/pdf");
            }

            export.FileName = $"estimate-{estimation.CreatedDate:yyyy-MM-dd}-{estimation.Id.ToString()[..8]}.pdf";
            export.ContentType = "application/pdf";
            export.SizeInBytes = pdfBytes.LongLength;
            export.BlobName = blobName;
            export.Status = EstimationExportStatus.Completed;
            export.CompletedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();

            // Best-effort cleanup of the previous PDF on a regenerate -- never fails the export
            // itself over it; DeleteAsync is already idempotent/no-op if the blob is missing.
            if (!string.IsNullOrEmpty(previousBlobName) && previousBlobName != blobName)
            {
                try
                {
                    await _fileStorageService.DeleteAsync(previousBlobName);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete previous export blob {BlobName} for {ExportId}.", previousBlobName, export.Id);
                }
            }

            // Notified only after the row is actually committed -- a consumer whose page is open
            // reacts to this the instant the job finishes instead of only finding out on their
            // next click of the export/download button (MyEstimates.razor's polling-on-click
            // fallback still covers a closed/reconnecting circuit).
            await _notifier.NotifyExportStatusChangedAsync(estimation.OwnerId, new EstimationExportStatusChangedMessage
            {
                EstimationId = export.EstimationId,
                ExportId = export.Id,
                Status = export.Status.ToString(),
                FileName = export.FileName,
                ContentType = export.ContentType
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while processing EstimationExportEntity {ExportId}.", exportId);
            await FailAsync(export, ex.Message, estimation?.OwnerId);
        }
    }

    private async Task FailAsync(EstimationExportEntity export, string errorMessage, Guid? consumerId)
    {
        export.Status = EstimationExportStatus.Failed;
        export.ErrorMessage = Truncate(errorMessage);
        export.CompletedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync();

        if (consumerId is { } id)
        {
            await _notifier.NotifyExportStatusChangedAsync(id, new EstimationExportStatusChangedMessage
            {
                EstimationId = export.EstimationId,
                ExportId = export.Id,
                Status = export.Status.ToString(),
                ErrorMessage = export.ErrorMessage
            });
        }
    }

    private static string Truncate(string value)
        => value.Length > MaxErrorMessageLength ? value[..MaxErrorMessageLength] : value;
}
