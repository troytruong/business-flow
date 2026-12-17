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

// The campaign exists and is a Draft (rules lock once it's been activated), and the priority is free.
// The rule itself -- trigger, conditions, reward events -- is SaveCampaignRuleRequest's annotations.
public class CreateCampaignRuleCommandValidationHandler : BaseCommandHandlerDataValidation<CreateCampaignRuleCommand, CampaignResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreateCampaignRuleCommandValidationHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        CreateCampaignRuleCommand command)
        : base(command)
    {
        _unitOfWork = unitOfWork;
    }

    [CommandDataValidationMethod(1, nameof(ValidateDraftAsync))]
    private async Task<CampaignResponse> ValidateDraftAsync(CancellationToken cancellationToken)
    {
        var status = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .Where(c => c.Id == _command.CampaignId)
            .Select(c => (CampaignStatus?)c.Status)
            .FirstOrDefaultAsync(cancellationToken);
        return status == null ? Response.Fail("Campaign not found.", CampaignCommandHandlerErrorCodes.NotFound)
            : status != CampaignStatus.Draft ? Response.Fail(CampaignRuleWrites.LockedMessage, CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
    }

    // A unique index backs this up against a concurrent save -- see the handler.
    [CommandDataValidationMethod(2, nameof(ValidatePriorityFreeAsync))]
    private async Task<CampaignResponse> ValidatePriorityFreeAsync(CancellationToken cancellationToken)
        => await _unitOfWork.CampaignRuleRepository.Query.AnyAsync(r => r.CampaignId == _command.CampaignId && r.Priority == _command.Request.Priority, cancellationToken)
            ? Response.Fail(CampaignRuleWrites.PriorityTaken(_command.Request.Priority), CampaignCommandHandlerErrorCodes.ValidationFailed)
            : Response.Ok();
}
