using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

// This handler checks the caller owns THIS estimation (same NotFound-not-Forbidden reasoning as
// every other single-estimation handler) and that the
// TARGET they're assigning is either a real, distinct NDISParticipant, or an email nobody has
// registered yet -- in which case this creates a PENDING invite row (ConsumerId null) rather than
// rejecting outright. See EstimationSharedConsumerEntity's own comment for how a pending row
// later resolves.
//
// Deliberately sends no email itself -- assigning a pending email only reserves an InviteToken for
// it; InviteSharedConsumerCommandHandler is the owner's separate, explicit "Invite" action that
// actually emails the invite (and is repeatable, unlike this one-shot sharing).
public class ShareConsumerToEstimationCommandHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<ShareConsumerToEstimationCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<ConsumerIdentityEntity> _consumerUnitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<ShareConsumerToEstimationCommandHandler> _logger;

    public ShareConsumerToEstimationCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<ConsumerIdentityEntity> consumerUnitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<ShareConsumerToEstimationCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(ShareConsumerToEstimationCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;
            // Validated before it gets here: annotations on the request, ShareConsumerToEstimationCommandValidationHandler
            // (the caller's own estimation; not themselves, not already assigned, a participant if registered).
            var email = command.Request.ConsumerEmail.Trim();

            var estimation = await _unitOfWork.EstimationRepository.Query
                .AsNoTracking()
                .Include(e => e.EstimationSupportItemPrices)
                .Include(e => e.SharedConsumers)
                .FirstAsync(e => e.Id == command.EstimationId, cancellationToken);

            // cms_consumer is a separate database from this estimation's cms_blazor -- the target's
            // id and name are copied, the same way OwnerId/OwnerFullName/OwnerEmail are denormalized
            // onto EstimationEntity itself. target == null is NOT rejected -- see class comment.
            var target = await _consumerUnitOfWork.ConsumerRepository.Query
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Email == email && !c.IsDeleted, cancellationToken);

            var sharedConsumer = new EstimationSharedConsumerEntity
            {
                EstimationId = estimation.Id,
                ConsumerId = target?.Id,
                ConsumerFullName = target?.FullName ?? string.Empty,
                ConsumerEmail = target?.Email ?? email,
                // Reserved up front so InviteSharedConsumerCommandHandler has a stable token to
                // embed in the invite/decline links the very first time the owner clicks Invite --
                // see EstimationSharedConsumerEntity's comment. Null for a real target: there's
                // nothing to invite when the sharing grants access immediately.
                InviteToken = target == null ? Guid.NewGuid().ToString("N") : null
            };

            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.EstimationSharedConsumerRepository.AddAsync(sharedConsumer);
                await uow.SaveChangesAsync(ct);
            }, cancellationToken);

            // estimation was loaded AsNoTracking(), so EF never fixes up its in-memory
            // SharedConsumers collection with the child just added above -- append it by hand so
            // the response reflects the sharing that was just made, not a stale snapshot.
            estimation.SharedConsumers.Add(sharedConsumer);
            return await ToResponseAsync(estimation.ToItemResult(consumer.Id));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling ShareConsumerToEstimationCommand for {EstimationId}", command.EstimationId);
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
