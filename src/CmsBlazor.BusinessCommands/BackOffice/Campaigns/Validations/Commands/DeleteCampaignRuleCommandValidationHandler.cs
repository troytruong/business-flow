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

// The rule exists in that campaign, and the campaign is a Draft.
public class DeleteCampaignRuleCommandValidationHandler : BaseCommandHandlerDataValidation<DeleteCampaignRuleCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public DeleteCampaignRuleCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        DeleteCampaignRuleCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateDraftAsync))]
    private async Task<CampaignResponse> ValidateDraftAsync(CancellationToken cancellationToken)
    {
        var status = await _unitOfWork.CampaignRuleRepository.Query
            .AsNoTracking()
            .Where(r => r.Id == _command.RuleId && r.CampaignId == _command.CampaignId)
            .Select(r => (CampaignStatus?)r.Campaign.Status)
            .FirstOrDefaultAsync(cancellationToken);
        return status == null ? Response.Fail("Rule not found.", CampaignCommandHandlerErrorCodes.NotFound)
            : status != CampaignStatus.Draft ? Response.Fail(CampaignRuleWrites.LockedMessage, CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }
}
