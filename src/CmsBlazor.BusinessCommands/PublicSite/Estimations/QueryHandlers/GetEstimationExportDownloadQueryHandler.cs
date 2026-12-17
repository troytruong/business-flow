using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Storage.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.QueryHandlers;

// Deliberately does NOT inherit BaseHandler -- see EstimationExportDownloadResult for why.
// Returns null when no export row is owned by this consumer for this estimation, when the row
// exists but hasn't finished rendering yet (Pending/Processing/Failed -- there's nothing to
// stream), or when it's Completed but its blob is missing; the controller maps all of these to 404.
public class GetEstimationExportDownloadQueryHandler : IRequestHandler<GetEstimationExportDownloadQuery, EstimationExportDownloadResult>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<GetEstimationExportDownloadQueryHandler> _logger;

    public GetEstimationExportDownloadQueryHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        IFileStorageService fileStorageService,
        ILogger<GetEstimationExportDownloadQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<EstimationExportDownloadResult> Handle(GetEstimationExportDownloadQuery query, CancellationToken cancellationToken)
    {
        var consumer = _identityContext.CurrentUser;

        var export = await _unitOfWork.EstimationExportRepository.Query
            .AsNoTracking()
            .Where(e => e.EstimationId == query.EstimationId &&
                (e.Estimation.OwnerId == consumer.Id || e.Estimation.SharedConsumers.Any(a => a.ConsumerId == consumer.Id)))
            .FirstOrDefaultAsync(cancellationToken);

        if (export == null || export.Status != EstimationExportStatus.Completed)
        {
            return null;
        }

        var content = await _fileStorageService.DownloadAsync(export.BlobName, cancellationToken);
        if (content == null)
        {
            _logger.LogError(
                "EstimationExport {ExportId} has a metadata row but its blob {BlobName} is missing from storage.",
                export.Id, export.BlobName);
            return null;
        }

        return new EstimationExportDownloadResult
        {
            Content = content,
            ContentType = export.ContentType,
            FileName = export.FileName
        };
    }
}
