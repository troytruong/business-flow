using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Attributes;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations.Commands;

// The redemption exists in that campaign and is still Pending -- a paid one stays paid. (A payout
// claiming it meanwhile is the handler's conditional update to settle.)
public class CancelRewardRedemptionCommandValidationHandler : BaseCommandHandlerDataValidation<CancelRewardRedemptionCommand, RewardRedemptionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CancelRewardRedemptionCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CancelRewardRedemptionCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidatePendingAsync))]
    private async Task<RewardRedemptionResponse> ValidatePendingAsync(CancellationToken cancellationToken)
    {
        var status = await _unitOfWork.RewardRedemptionRepository.Query
            .AsNoTracking()
            .Where(r => r.Id == _command.RedemptionId && r.CampaignId == _command.CampaignId)
            .Select(r => (RewardRedemptionStatus?)r.Status)
            .FirstOrDefaultAsync(cancellationToken);
        return status == null ? Response.Fail("Redemption not found.", CampaignCommandHandlerErrorCodes.NotFound)
            : status != RewardRedemptionStatus.Pending ? Response.Fail($"Only a pending redemption can be cancelled -- this one is {status}.", CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
