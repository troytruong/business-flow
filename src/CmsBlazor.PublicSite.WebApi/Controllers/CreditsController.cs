using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// The calling consumer's own credits -- "mine" only, resolved from the token, like
// ConsumerProfileController; a consumer can never read anybody else's -- and buying more.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class CreditsController : ControllerBase
{
    private readonly IMediator _mediator;

    public CreditsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMyCredit()
        => (await _mediator.Send(new GetMyCreditQuery())).ToActionResult();

    [HttpGet("mine/history")]
    public async Task<IActionResult> GetMyCreditHistory([FromQuery] SearchCriteriaMyCreditHistoryRequest request)
        => (await _mediator.Send(new GetMyCreditHistoryQuery(request))).ToActionResult();

    // Pending ones included: they credit nothing until an admin completes them.
    [HttpGet("mine/purchases")]
    public async Task<IActionResult> GetMyCreditPurchases([FromQuery] SearchCriteriaCreditPurchaseRequest request)
        => (await _mediator.Send(new GetMyCreditPurchasesQuery(request))).ToActionResult();

    // Paid with one of the caller's own payment methods; created Pending until an admin confirms
    // the money arrived.
    [HttpPost("purchase")]
    public async Task<IActionResult> PurchaseCredits([FromBody] PurchaseCreditsRequest request)
        => (await _mediator.Send(new PurchaseCreditsCommand(request))).ToActionResult();
}
