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

// Visible to the owner or a consumer it's been shared with -- including a still-PENDING invite to this
// consumer's own email (see EstimationSharedConsumerEntity). Anyone else gets NotFound, not Forbidden.
public class GetEstimationByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetEstimationByIdQuery, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;

    public GetEstimationByIdQueryValidationHandler(
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        GetEstimationByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
    }

    [CommandDataValidationMethod(1, nameof(ValidateVisibleAsync))]
    private async Task<EstimationResponse> ValidateVisibleAsync(CancellationToken cancellationToken)
    {
        var consumer = _identityContext.CurrentUser;
        return await _unitOfWork.EstimationRepository.Query.AnyAsync(e => e.Id == _command.Id &&
                (e.OwnerId == consumer.Id || e.SharedConsumers.Any(a =>
                    a.ConsumerId == consumer.Id || (a.ConsumerId == null && a.ConsumerEmail == consumer.Email))),
                cancellationToken)
            ? Response.Ok()
            : Response.Fail("Estimation not found.", EstimationQueryHandlerErrorCodes.NotFound);
    }
}
