using CmsBlazor.BusinessCommands.PublicSite.Credits.Interfaces.Queries;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// What things cost, for any signed-in consumer -- so the estimate tool can show the price before a
// consumer commits to creating an estimation, and the Buy credits page what credits cost.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProductsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // 404 while estimations can't be created (no current price, or the product is inactive).
    [HttpGet("estimation")]
    public async Task<IActionResult> GetEstimationPrice()
        => (await _mediator.Send(new GetEstimationPriceQuery())).ToActionResult();

    // The Credit product's variants on sale, each with its price per Point. 404 while none is.
    [HttpGet("credit")]
    public async Task<IActionResult> GetCreditOffer()
        => (await _mediator.Send(new GetCreditOfferQuery())).ToActionResult();
}
