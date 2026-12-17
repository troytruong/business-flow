using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Hangfire;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

public class ExportEstimationCommandHandler :
    BaseHandler<EstimationExportItemResult, EstimationExportResponse>,
    IRequestHandler<ExportEstimationCommand, EstimationExportResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<ExportEstimationCommandHandler> _logger;

    public ExportEstimationCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IBackgroundJobClient backgroundJobClient,
        ILogger<ExportEstimationCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public async Task<EstimationExportResponse> Handle(ExportEstimationCommand command, CancellationToken cancellationToken)
    {
        // The caller owns the estimation or it's been shared with them --
        // ExportEstimationCommandValidationHandler checked.

        // Get-or-create -- an export, once created, is never regenerated (the enforcing unique
        // index on EstimationId backs this up at the DB level too). This covers all four
        // statuses: a Pending/Processing row means a job is already in flight, and a
        // Completed/Failed row is a final outcome -- either way, nothing new is enqueued.
        var existingExport = await _unitOfWork.EstimationExportRepository.Query
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstimationId == command.EstimationId, cancellationToken);

        if (existingExport != null)
        {
            return await ToResponseAsync(existingExport.ToItemResult());
        }

        try
        {
            var exportEntity = new EstimationExportEntity
            {
                EstimationId = command.EstimationId
            };

            var response = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.EstimationExportRepository.AddAsync(exportEntity);
                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(exportEntity.ToItemResult());
            }, cancellationToken);

            // Enqueued only after ExecuteInTransactionAsync returns, i.e. after the transaction
            // commits -- enqueuing from inside the lambda would race the job against the commit,
            // since Hangfire could dequeue and start processing before this transaction lands.
            _backgroundJobClient.Enqueue<EstimationExportProcessor>(p => p.ProcessAsync(exportEntity.Id));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling ExportEstimationCommand for {EstimationId}", command.EstimationId);
            return Response.Fail("An error occurred while exporting the estimation to PDF.", EstimationCommandHandlerErrorCodes.ExportFailed);
        }
    }
}
