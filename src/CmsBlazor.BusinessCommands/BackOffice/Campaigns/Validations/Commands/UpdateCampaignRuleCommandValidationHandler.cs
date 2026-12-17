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

// The rule exists in that campaign, the campaign is a Draft, and no OTHER rule of it has the priority.
// The rule itself -- trigger, conditions, reward events -- is SaveCampaignRuleRequest's annotations.
public class UpdateCampaignRuleCommandValidationHandler : BaseCommandHandlerDataValidation<UpdateCampaignRuleCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public UpdateCampaignRuleCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        UpdateCampaignRuleCommand command)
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

    // A unique index backs this up against a concurrent save -- see the handler.
    [CommandDataValidationMethod(2, nameof(ValidatePriorityFreeAsync))]
    private async Task<CampaignResponse> ValidatePriorityFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CampaignRuleRepository.Query.AnyAsync(
                r => r.CampaignId == _command.CampaignId && r.Id != _command.RuleId && r.Priority == _command.Request.Priority, cancellationToken)
            ? Response.Fail(CampaignRuleWrites.PriorityTaken(_command.Request.Priority), CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
}
