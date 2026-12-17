using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// NDIS Support Catalogue — SUPPORT_ITEM. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]
public class NDISSupportItemsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportItemsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetNDISSupportItems([FromQuery] SearchCriteriaNDISSupportItemRequest request)
        => (await _mediator.Send(new GetNDISSupportItemsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetNDISSupportItemById(Guid id)
        => (await _mediator.Send(new GetNDISSupportItemByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateNDISSupportItem([FromBody] CreateNDISSupportItemRequest request)
        => (await _mediator.Send(new CreateNDISSupportItemCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateNDISSupportItem(Guid id, [FromBody] UpdateNDISSupportItemRequest request)
        => (await _mediator.Send(new UpdateNDISSupportItemCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteNDISSupportItem(Guid id)
        => (await _mediator.Send(new DeleteNDISSupportItemCommand(id))).ToActionResult();
}
