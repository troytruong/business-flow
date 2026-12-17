using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// The unit-type master list -- Each, Point. A product type is sold in exactly one of them.
// Admin-only.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class UnitTypesController : ControllerBase
{
    private readonly IMediator _mediator;

    public UnitTypesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetUnitTypes([FromQuery] SearchCriteriaUnitTypeRequest request)
        => (await _mediator.Send(new GetUnitTypesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUnitTypeById(Guid id)
        => (await _mediator.Send(new GetUnitTypeByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateUnitType([FromBody] CreateUnitTypeRequest request)
        => (await _mediator.Send(new CreateUnitTypeCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUnitType(Guid id, [FromBody] UpdateUnitTypeRequest request)
        => (await _mediator.Send(new UpdateUnitTypeCommand(id, request))).ToActionResult();
}
