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
public class GetRewardRedemptionsQueryValidationHandler : BaseCommandHandlerDataValidation<GetRewardRedemptionsQuery, RewardRedemptionPaginatedResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public GetRewardRedemptionsQueryValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        GetRewardRedemptionsQuery query)
        : base(query)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateCampaignExistsAsync))]
    private async Task<RewardRedemptionPaginatedResponse> ValidateCampaignExistsAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CampaignRepository.Query.AnyAsync(c => c.Id == _command.CampaignId, cancellationToken)
            ? Response.Ok()
            : Response.Fail("Campaign not found.", CampaignQueryHandlerErrorCodes.NotFound);
}
