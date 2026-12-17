using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Product types, each sold in ONE unit and paid in ONE currency (both master data). Admin-only.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class ProductTypesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProductTypesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetProductTypes([FromQuery] SearchCriteriaProductTypeRequest request)
        => (await _mediator.Send(new GetProductTypesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProductTypeById(Guid id)
        => (await _mediator.Send(new GetProductTypeByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateProductType([FromBody] CreateProductTypeRequest request)
        => (await _mediator.Send(new CreateProductTypeCommand(request))).ToActionResult();

    // The currency and unit can change only while the type has no products.
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProductType(Guid id, [FromBody] UpdateProductTypeRequest request)
        => (await _mediator.Send(new UpdateProductTypeCommand(id, request))).ToActionResult();
}
