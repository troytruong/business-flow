using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// A consumer's own campaign rewards. Signed-in consumers only -- a register-page offer would need an
// anonymous action, which hasn't been approved.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class CampaignsController : ControllerBase
{
    private readonly IMediator _mediator;

    public CampaignsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Pending (on its way) and Granted rewards, newest first.
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyRewardRedemptions([FromQuery] SearchCriteriaMyRewardRedemptionRequest request)
        => (await _mediator.Send(new GetMyRewardRedemptionsQuery(request))).ToActionResult();
}
