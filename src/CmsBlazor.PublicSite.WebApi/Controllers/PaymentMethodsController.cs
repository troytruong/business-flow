using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// The calling consumer's OWN payment methods -- what they pay for credits with. There is no owner in
// any route or body: it is always the caller, so nobody can list, use or delete anybody else's.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class PaymentMethodsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PaymentMethodsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyPaymentMethods([FromQuery] SearchCriteriaMyPaymentMethodRequest request)
        => (await _mediator.Send(new GetMyPaymentMethodsQuery(request))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateMyPaymentMethod([FromBody] CreateMyPaymentMethodRequest request)
        => (await _mediator.Send(new CreateMyPaymentMethodCommand(request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteMyPaymentMethod(Guid id)
        => (await _mediator.Send(new DeleteMyPaymentMethodCommand(id))).ToActionResult();
}
