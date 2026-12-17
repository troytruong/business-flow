using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.QueryHandlers;

public class GetEstimationByIdQueryHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<GetEstimationByIdQuery, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<GetEstimationByIdQueryHandler> _logger;

    public GetEstimationByIdQueryHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<GetEstimationByIdQueryHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(GetEstimationByIdQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;

            // Viewable by the owner OR by a consumer it's been assigned to (view-only -- see
            // EstimationSharedConsumerEntity); anyone else gets NotFound rather than Forbidden
            // so we don't reveal that another consumer's estimation exists. The second
            // SharedConsumers.Any() arm also matches a still-PENDING invite (ConsumerId null) by
            // this consumer's own email -- see EstimationSharedConsumerEntity's comment.
            var estimation = await _unitOfWork.EstimationRepository.Query
                .AsNoTracking()
                .Include(e => e.EstimationSupportItemPrices)
                .Include(e => e.SharedConsumers)
                .FirstAsync(e => e.Id == query.Id &&
                    (e.OwnerId == consumer.Id || e.SharedConsumers.Any(a =>
                        a.ConsumerId == consumer.Id || (a.ConsumerId == null && a.ConsumerEmail == consumer.Email))),
                    cancellationToken); // it exists -- its validation handler checked

            // First view since the invited email registered -- resolve the pending row now so it
            // shows the consumer's real name from here on and future queries can match it by
            // ConsumerId directly. A no-op find for every already-resolved/owner-only view.
            var pendingSharing = estimation.SharedConsumers
                .FirstOrDefault(a => a.ConsumerId == null && a.ConsumerEmail == consumer.Email);
            if (pendingSharing != null)
            {
                await ResolvePendingSharingAsync(pendingSharing.Id, consumer.Id, consumer.FullName, cancellationToken);
                pendingSharing.ConsumerId = consumer.Id;
                pendingSharing.ConsumerFullName = consumer.FullName;
            }

            return await ToResponseAsync(estimation.ToItemResult(consumer.Id));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling GetEstimationByIdQuery for {Id}", query.Id);
            return Response.Fail("An error occurred while processing the request.", EstimationQueryHandlerErrorCodes.InternalError);
        }
    }

    // Small, idempotent write inside an otherwise read-only query handler -- deliberate, see the
    // call site's comment. Loaded fresh (not AsNoTracking) so mutating it is picked up by
    // SaveChangesAsync's automatic DetectChanges the same way every other tracked-entity update in
    // this codebase works; failure here must not fail the read itself, since the estimation is
    // already genuinely visible to this consumer via the email match regardless of whether the
    // backfill succeeds.
    private async Task ResolvePendingSharingAsync(Guid sharedConsumerId, Guid consumerId, string consumerFullName, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var sharing = await uow.EstimationSharedConsumerRepository.Query
                    .FirstOrDefaultAsync(a => a.Id == sharedConsumerId, ct);
                if (sharing == null)
                {
                    return;
                }

                sharing.ConsumerId = consumerId;
                sharing.ConsumerFullName = consumerFullName;

                await uow.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Estimation is visible via a pending sharing for consumer {ConsumerId}, but resolving sharing {SharedConsumerId} failed.", consumerId, sharedConsumerId);
        }
    }
}
