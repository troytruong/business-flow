using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Queries;

// The campaign exists.
public class GetCampaignByIdQueryValidationHandler : BaseCommandHandlerDataValidation<GetCampaignByIdQuery, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetCampaignByIdQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetCampaignByIdQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateExistsAsync))]
    private async Task<CampaignResponse> ValidateExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CampaignRepository.Query.AnyAsync(e => e.Id == _command.Id, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Campaign not found.", CampaignQueryHandlerErrorCodes.NotFound);
}
