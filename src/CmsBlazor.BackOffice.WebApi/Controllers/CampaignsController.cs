using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.Database.Cms.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Campaigns: rules that reward consumers for what they do, paid from the funder's budget. Admin only.
// A rule is saved whole (conditions and reward events together) and only on a Draft; activating and
// resuming are the funder's (403 for anyone else). "process" runs the engine once, inline.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class CampaignsController : ControllerBase
{
    private readonly IMediator _mediator;

    public CampaignsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // What a rule can react to and test -- the rule editor is built from it.
    [HttpGet("catalogue")]
    public async Task<IActionResult> GetCatalogue()
        => (await _mediator.Send(new GetCampaignCatalogueQuery())).ToActionResult();

    [HttpGet]
    public async Task<IActionResult> GetCampaigns([FromQuery] SearchCriteriaCampaignRequest request)
        => (await _mediator.Send(new GetCampaignsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCampaign(Guid id)
        => (await _mediator.Send(new GetCampaignByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateCampaign([FromBody] CreateCampaignRequest request)
        => (await _mediator.Send(new CreateCampaignCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCampaign(Guid id, [FromBody] UpdateCampaignRequest request)
        => (await _mediator.Send(new UpdateCampaignCommand(id, request))).ToActionResult();

    // Drafts only.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCampaign(Guid id)
        => (await _mediator.Send(new DeleteCampaignCommand(id))).ToActionResult();

    [HttpPost("{id:guid}/rules")]
    public async Task<IActionResult> CreateRule(Guid id, [FromBody] SaveCampaignRuleRequest request)
        => (await _mediator.Send(new CreateCampaignRuleCommand(id, request))).ToActionResult();

    [HttpPut("{id:guid}/rules/{ruleId:guid}")]
    public async Task<IActionResult> UpdateRule(Guid id, Guid ruleId, [FromBody] SaveCampaignRuleRequest request)
        => (await _mediator.Send(new UpdateCampaignRuleCommand(id, ruleId, request))).ToActionResult();

    [HttpDelete("{id:guid}/rules/{ruleId:guid}")]
    public async Task<IActionResult> DeleteRule(Guid id, Guid ruleId)
        => (await _mediator.Send(new DeleteCampaignRuleCommand(id, ruleId))).ToActionResult();

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id)
        => (await _mediator.Send(new ChangeCampaignStatusCommand(id, CampaignStatusAction.Activate))).ToActionResult();

    [HttpPost("{id:guid}/pause")]
    public async Task<IActionResult> Pause(Guid id)
        => (await _mediator.Send(new ChangeCampaignStatusCommand(id, CampaignStatusAction.Pause))).ToActionResult();

    [HttpPost("{id:guid}/resume")]
    public async Task<IActionResult> Resume(Guid id)
        => (await _mediator.Send(new ChangeCampaignStatusCommand(id, CampaignStatusAction.Resume))).ToActionResult();

    [HttpPost("{id:guid}/end")]
    public async Task<IActionResult> End(Guid id)
        => (await _mediator.Send(new ChangeCampaignStatusCommand(id, CampaignStatusAction.End))).ToActionResult();

    [HttpPost("{id:guid}/clone")]
    public async Task<IActionResult> Clone(Guid id, [FromBody] CloneCampaignRequest request)
        => (await _mediator.Send(new CloneCampaignCommand(id, request))).ToActionResult();

    [HttpGet("{id:guid}/redemptions")]
    public async Task<IActionResult> GetRedemptions(
        Guid id,
        [FromQuery] RewardRedemptionStatus? status,
        [FromQuery] Guid? ruleId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 25)
        => (await _mediator.Send(new GetRewardRedemptionsQuery(id, status, ruleId, pageNumber, pageSize))).ToActionResult();

    [HttpPost("{id:guid}/redemptions/{redemptionId:guid}/cancel")]
    public async Task<IActionResult> CancelRedemption(Guid id, Guid redemptionId)
        => (await _mediator.Send(new CancelRewardRedemptionCommand(id, redemptionId))).ToActionResult();

    // "Process now": close ended campaigns, discover, evaluate and pay out once.
    [HttpPost("process")]
    public async Task<IActionResult> Process()
        => (await _mediator.Send(new RunCampaignsCommand())).ToActionResult();
}
