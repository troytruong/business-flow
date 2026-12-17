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

// The caller owns the estimation.
public class UpdateEstimationAliasNameCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateEstimationAliasNameCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public UpdateEstimationAliasNameCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        UpdateEstimationAliasNameCommand command)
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
        return await _unitOfWork.EstimationRepository.Query.AnyAsync(e => e.Id == _command.Id && e.OwnerId == consumerId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Estimation not found.", EstimationCommandHandlerErrorCodes.NotFound);
    }
}
