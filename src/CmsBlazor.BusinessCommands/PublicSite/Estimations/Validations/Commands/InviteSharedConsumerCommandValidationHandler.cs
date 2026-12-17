using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Validations.Commands;

// The caller owns the estimation, and the consumer assigned to it hasn't joined yet -- only a pending
// sharing (an email with no account) has anyone to invite.
public class InviteSharedConsumerCommandValidationHandler : BaseCommandHandlerDataValidation<InviteSharedConsumerCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public InviteSharedConsumerCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        InviteSharedConsumerCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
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

    [CommandDataValidationMethod(2, nameof(ValidateSharedConsumerAsync))]
    private async Task<EstimationResponse> ValidateSharedConsumerAsync(CancellationToken cancellationToken)
        => await _unitOfWork.EstimationSharedConsumerRepository.Query.AnyAsync(
                a => a.Id == _command.SharedConsumerId && a.EstimationId == _command.EstimationId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("That consumer isn't assigned to this estimation.", EstimationCommandHandlerErrorCodes.NotFound);

    [CommandDataValidationMethod(3, nameof(ValidatePendingAsync))]
    private async Task<EstimationResponse> ValidatePendingAsync(CancellationToken cancellationToken)
        => await _unitOfWork.EstimationSharedConsumerRepository.Query.AnyAsync(a => a.Id == _command.SharedConsumerId && a.ConsumerId != null, cancellationToken)
            ? Response.Fail("That consumer has already joined -- there's nothing to invite.", EstimationCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
}
