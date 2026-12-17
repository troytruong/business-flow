using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.PublicSite.Security.Enums;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Validations.Commands;

// The caller owns the estimation, and the email isn't theirs or already assigned to it. An email with no
// account is fine -- the sharing waits as an invite -- but a registered one must be an NDIS Participant.
// cms_consumer is a separate database: no FK enforces any of this.
public class ShareConsumerToEstimationCommandValidationHandler : BaseCommandHandlerDataValidation<ShareConsumerToEstimationCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IConsumerUnitOfWork<ConsumerIdentityEntity> _consumerUnitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public ShareConsumerToEstimationCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<ConsumerIdentityEntity> consumerUnitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ShareConsumerToEstimationCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _consumerUnitOfWork = consumerUnitOfWork;
        _identityContext = identityContext;
    }

    // The caller's own estimation -- NotFound, not Forbidden, so another consumer's isn't confirmed to exist.
    [CommandDataValidationMethod(1, nameof(ValidateOwnedAsync))]
    private async Task<EstimationResponse> ValidateOwnedAsync(CancellationToken cancellationToken)
    {
        var consumerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.EstimationRepository.Query.AnyAsync(e => e.Id == _command.EstimationId && e.OwnerId == consumerId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Estimation not found.", EstimationCommandHandlerErrorCodes.NotFound);
    }

    [CommandDataValidationMethod(2, nameof(ValidateConsumerAsync))]
    private async Task<EstimationResponse> ValidateConsumerAsync(CancellationToken cancellationToken)
    {
        var email = _command.Request.ConsumerEmail.Trim();
        if (email.Equals(_identityContext.CurrentUser.Email, StringComparison.OrdinalIgnoreCase))
        {
            return Response.Fail("You can't assign yourself to your own estimation.", EstimationCommandHandlerErrorCodes.ValidationFailed);
        }

        var assigned = await _unitOfWork.EstimationSharedConsumerRepository.Query
            .AsNoTracking()
            .Where(a => a.EstimationId == _command.EstimationId)
            .Select(a => a.ConsumerEmail)
            .ToListAsync(cancellationToken);
        if (assigned.Any(a => a.Equals(email, StringComparison.OrdinalIgnoreCase)))
        {
            return Response.Fail("That consumer is already assigned to this estimation.", EstimationCommandHandlerErrorCodes.ValidationFailed);
        }

        var target = await _consumerUnitOfWork.ConsumerRepository.Query
            .AsNoTracking()
            .Include(c => c.Roles)
            .FirstOrDefaultAsync(c => c.Email == email && !c.IsDeleted, cancellationToken);
        return target != null && target.Roles.All(r => r.Name != ConsumerRoles.NDISParticipant.ToString())
            ? Response.Fail("Only an NDIS Participant can be assigned to an estimation.", EstimationCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
