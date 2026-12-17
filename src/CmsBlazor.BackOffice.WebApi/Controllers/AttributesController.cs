using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// The attribute master list. An attribute is assigned to products on the Products API, and each of a
// product's variants holds its own value for it. Admin-only.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class AttributesController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttributesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAttributes([FromQuery] SearchCriteriaAttributeRequest request)
        => (await _mediator.Send(new GetAttributesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAttributeById(Guid id)
        => (await _mediator.Send(new GetAttributeByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateAttribute([FromBody] CreateAttributeRequest request)
        => (await _mediator.Send(new CreateAttributeCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAttribute(Guid id, [FromBody] UpdateAttributeRequest request)
        => (await _mediator.Send(new UpdateAttributeCommand(id, request))).ToActionResult();
}
