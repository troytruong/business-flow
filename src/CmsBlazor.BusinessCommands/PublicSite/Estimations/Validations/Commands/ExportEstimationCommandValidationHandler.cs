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

// The caller owns the estimation OR it's been shared with them (view-only access includes exporting the
// read-only PDF) -- NotFound, not Forbidden, for anybody else.
public class ExportEstimationCommandValidationHandler : BaseCommandHandlerDataValidation<ExportEstimationCommand, EstimationExportResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public ExportEstimationCommandValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ExportEstimationCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateVisibleAsync))]
    private async Task<EstimationExportResponse> ValidateVisibleAsync(CancellationToken cancellationToken)
    {
        var consumerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.EstimationRepository.Query.AnyAsync(e => e.Id == _command.EstimationId
                && (e.OwnerId == consumerId || e.SharedConsumers.Any(a => a.ConsumerId == consumerId)), cancellationToken)
            ? Response.Ok()
            : Response.Fail("Estimation not found.", EstimationCommandHandlerErrorCodes.NotFound);
    }
}
