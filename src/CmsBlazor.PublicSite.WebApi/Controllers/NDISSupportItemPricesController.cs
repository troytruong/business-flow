using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// NDIS Support Catalogue — SUPPORT_ITEM_PRICE. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class NDISSupportItemPricesController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportItemPricesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("item/{supportItemNumber}")]
    public async Task<IActionResult> GetNDISSupportItemPricesBySupportItemNumber(string supportItemNumber, [FromQuery] SearchCriteriaNDISSupportItemPriceRequest request)
        => (await _mediator.Send(new GetNDISSupportItemPricesBySupportItemNumberQuery(supportItemNumber, request))).ToActionResult();
}
