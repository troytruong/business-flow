using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor, BackOfficeRoles.Author)]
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

    [HttpPost]
    public async Task<IActionResult> CreatePage([FromBody] CreatePageRequest request)
    {
        var result = await _mediator.Send(new CreatePageCommand(request));
        if (result == null)
            return BadRequest(result?.Fail("Failed to create page."));

        return result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdatePage(Guid id, [FromBody] UpdatePageRequest request)
    {
        var result = await _mediator.Send(new UpdatePageCommand(id, request));
        if (result == null)
            return NotFound(result?.Fail("Page not found."));

        return result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeletePage(Guid id)
    {
        var result = await _mediator.Send(new DeletePageCommand(id));
        if (result == null)
            return NotFound(result?.Fail("Page not found."));

        return result.ToActionResult();
    }
}
