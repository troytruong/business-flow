using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Validations.Commands;

// The token still names a sharing. Anonymous: the token is the invited person's only credential, so
// there is no caller to scope by.
public class DeclineEstimationSharingCommandValidationHandler : BaseCommandHandlerDataValidation<DeclineEstimationSharingCommand, EstimationSharedConsumerResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;

    public DeclineEstimationSharingCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        DeclineEstimationSharingCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateTokenAsync))]
    private async Task<EstimationSharedConsumerResponse> ValidateTokenAsync(CancellationToken cancellationToken)
    {
        var token = _command.Token?.Trim();
        return !string.IsNullOrEmpty(token)
            && await _unitOfWork.EstimationSharedConsumerRepository.Query.AnyAsync(a => a.InviteToken == token, cancellationToken)
            ? Response.Ok()
            : Response.Fail("This invite link is invalid or has already been used.", EstimationCommandHandlerErrorCodes.NotFound);
    }
}
