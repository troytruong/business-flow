using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Requests;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// NDIS Support Catalogue — SUPPORT_CATEGORY. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class NDISSupportCategoriesController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportCategoriesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetNDISSupportCategories([FromQuery] SearchCriteriaNDISSupportCategoryRequest request)
        => (await _mediator.Send(new GetNDISSupportCategoriesQuery(request))).ToActionResult();
}
