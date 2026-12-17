using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Validations.Queries;

// An export exists for an estimation the caller owns or has been shared -- checked through the join back
// to Estimations, never EstimationId alone.
public class GetEstimationExportQueryValidationHandler : BaseCommandHandlerDataValidation<GetEstimationExportQuery, EstimationExportResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public GetEstimationExportQueryValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        GetEstimationExportQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExportVisibleAsync))]
    private async Task<EstimationExportResponse> ValidateExportVisibleAsync(CancellationToken cancellationToken)
    {
        var consumerId = _identityContext.CurrentUser.Id;
        return await _unitOfWork.EstimationExportRepository.Query.AnyAsync(e => e.EstimationId == _command.EstimationId &&
                (e.Estimation.OwnerId == consumerId || e.Estimation.SharedConsumers.Any(a => a.ConsumerId == consumerId)),
                cancellationToken)
            ? Response.Ok()
            : Response.Fail("No export exists for this estimation yet.", EstimationQueryHandlerErrorCodes.NotFound);
    }
}
