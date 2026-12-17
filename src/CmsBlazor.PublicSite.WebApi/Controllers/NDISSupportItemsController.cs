using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// NDIS Support Catalogue — SUPPORT_ITEM / SUPPORT_ITEM_PRICE. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class NDISSupportItemsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportItemsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("category/{supportCategoryNumber:int}")]
    public async Task<IActionResult> GetNDISSupportItemsBySupportCategoryNumber(int supportCategoryNumber, [FromQuery] SearchCriteriaNDISSupportItemRequest request)
        => (await _mediator.Send(new GetNDISSupportItemsBySupportCategoryNumberQuery(supportCategoryNumber, request))).ToActionResult();
}
