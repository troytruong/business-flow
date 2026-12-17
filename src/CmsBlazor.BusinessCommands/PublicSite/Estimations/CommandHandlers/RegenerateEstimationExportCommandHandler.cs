using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Hangfire;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

public class RegenerateEstimationExportCommandHandler :
    BaseHandler<EstimationExportItemResult, EstimationExportResponse>,
    IRequestHandler<RegenerateEstimationExportCommand, EstimationExportResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<RegenerateEstimationExportCommandHandler> _logger;

    public RegenerateEstimationExportCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IBackgroundJobClient backgroundJobClient,
        ILogger<RegenerateEstimationExportCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public async Task<EstimationExportResponse> Handle(RegenerateEstimationExportCommand command, CancellationToken cancellationToken)
    {
        // Owner-only, and an export exists that isn't in progress --
        // RegenerateEstimationExportCommandValidationHandler checked.
        var exportEntity = await _unitOfWork.EstimationExportRepository.Query
            .FirstAsync(e => e.EstimationId == command.EstimationId, cancellationToken);

        try
        {
            var response = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                exportEntity.Status = EstimationExportStatus.Pending;
                exportEntity.ErrorMessage = null;
                exportEntity.StartedAt = null;
                exportEntity.CompletedAt = null;
                exportEntity.FileName = string.Empty;
                exportEntity.ContentType = string.Empty;
                exportEntity.SizeInBytes = 0;
                // BlobName deliberately left as-is -- EstimationExportProcessor reads it to delete
                // the previous PDF once the new one is uploaded, then overwrites it itself.

                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(exportEntity.ToItemResult());
            }, cancellationToken);

            // Enqueued only after the transaction commits -- same ordering/reasoning as
            // ExportEstimationCommandHandler.
            _backgroundJobClient.Enqueue<EstimationExportProcessor>(p => p.ProcessAsync(exportEntity.Id));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RegenerateEstimationExportCommand for {EstimationId}", command.EstimationId);
            return Response.Fail("An error occurred while regenerating the estimation's PDF.", EstimationCommandHandlerErrorCodes.ExportFailed);
        }
    }
}
