using CmsBlazor.BusinessCommands.PublicSite.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

[ApiController]
[Route("api/[controller]/v1")]
[AllowAnonymous]
public class PagesController : ControllerBase
{
    private readonly IMediator _mediator;

    public PagesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetPages([FromQuery] SearchCriteriaPageRequest request)
    {
        var result = await _mediator.Send(new GetPagesQuery(request));
        return result.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetPageById(Guid id)
    {
        var result = await _mediator.Send(new GetPageByIdQuery(id));
        return result.ToActionResult();
    }
}
