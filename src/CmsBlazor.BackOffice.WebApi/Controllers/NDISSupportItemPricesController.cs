using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// NDIS Support Catalogue — SUPPORT_ITEM_PRICE. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]
public class NDISSupportItemPricesController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportItemPricesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetNDISSupportItemPrices([FromQuery] SearchCriteriaNDISSupportItemPriceRequest request)
        => (await _mediator.Send(new GetNDISSupportItemPricesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetNDISSupportItemPriceById(Guid id)
        => (await _mediator.Send(new GetNDISSupportItemPriceByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateNDISSupportItemPrice([FromBody] CreateNDISSupportItemPriceRequest request)
        => (await _mediator.Send(new CreateNDISSupportItemPriceCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateNDISSupportItemPrice(Guid id, [FromBody] UpdateNDISSupportItemPriceRequest request)
        => (await _mediator.Send(new UpdateNDISSupportItemPriceCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteNDISSupportItemPrice(Guid id)
        => (await _mediator.Send(new DeleteNDISSupportItemPriceCommand(id))).ToActionResult();
}
