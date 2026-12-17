using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using Hangfire;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

// The owner-triggered counterpart to ShareConsumerToEstimationCommandHandler's now-silent pending
// row creation -- adding an unregistered email no longer emails them automatically (see that
// handler's comment); this is the explicit "Invite" action the owner takes instead.
// Deliberately repeatable (a resend): nothing here marks the row as "already invited" in a way that
// blocks a second call, InvitedDate is simply overwritten with the latest send time. Only
// meaningful for a still-pending row (ConsumerId == null) -- once the target registers and the row
// resolves, they already have access and there's nothing left to invite.
public class InviteSharedConsumerCommandHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<InviteSharedConsumerCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<InviteSharedConsumerCommandHandler> _logger;

    public InviteSharedConsumerCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        IBackgroundJobClient backgroundJobClient,
        ILogger<InviteSharedConsumerCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(InviteSharedConsumerCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;

            // The caller's own, and the consumer assigned to it hasn't joined yet --
            // InviteSharedConsumerCommandValidationHandler checked.
            var estimation = await _unitOfWork.EstimationRepository.Query
                .Include(e => e.EstimationSupportItemPrices)
                .Include(e => e.SharedConsumers)
                .FirstAsync(e => e.Id == command.EstimationId, cancellationToken);

            var sharedConsumer = estimation.SharedConsumers.First(a => a.Id == command.SharedConsumerId);

            // Rows created before this feature shipped may not have a token yet -- generate one on
            // first invite rather than backfilling every existing row via a migration.
            if (string.IsNullOrEmpty(sharedConsumer.InviteToken))
            {
                sharedConsumer.InviteToken = Guid.NewGuid().ToString("N");
            }
            sharedConsumer.InvitedDate = DateTime.UtcNow;

            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.SaveChangesAsync(ct);
            }, cancellationToken);

            var response = await ToResponseAsync(estimation.ToItemResult(consumer.Id));

            // Enqueued only after the transaction above commits -- enqueuing from inside the
            // transaction lambda would race the job against the commit, since Hangfire could
            // dequeue and start processing before the InvitedDate/InviteToken write actually lands
            // (same ordering rule as ExportEstimationCommandHandler's enqueue). EstimationSharingInviteProcessor
            // re-reads the row itself rather than being handed ownerFullName/consumerEmail/InviteToken
            // directly, so it always sees the state that was actually committed.
            _backgroundJobClient.Enqueue<EstimationSharingInviteProcessor>(
                p => p.ProcessAsync(estimation.Id, sharedConsumer.Id));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling InviteSharedConsumerCommand for {EstimationId}", command.EstimationId);
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
