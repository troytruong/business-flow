using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Products, their attributes, their variants and each variant's price (in its type's unit and
// currency). Every change answers with the whole product. Admin-only: a price is what every buyer
// pays.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class ProductsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProductsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetProducts([FromQuery] SearchCriteriaProductRequest request)
        => (await _mediator.Send(new GetProductsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProductById(Guid id)
        => (await _mediator.Send(new GetProductByIdQuery(id))).ToActionResult();

    // Created with its type, its attributes and a first (default) variant with at least one price.
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
        => (await _mediator.Send(new CreateProductCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductRequest request)
        => (await _mediator.Send(new UpdateProductCommand(id, request))).ToActionResult();

    [HttpPost("{id:guid}/attributes")]
    public async Task<IActionResult> AssignProductAttribute(Guid id, [FromBody] AssignProductAttributeRequest request)
        => (await _mediator.Send(new AssignProductAttributeCommand(id, request))).ToActionResult();

    // Refused while any variant still has a value for it.
    [HttpDelete("{id:guid}/attributes/{attributeId:guid}")]
    public async Task<IActionResult> RemoveProductAttribute(Guid id, Guid attributeId)
        => (await _mediator.Send(new RemoveProductAttributeCommand(id, attributeId))).ToActionResult();

    [HttpGet("{id:guid}/variants")]
    public async Task<IActionResult> GetVariants(Guid id, [FromQuery] SearchCriteriaVariantRequest request)
        => (await _mediator.Send(new GetVariantsQuery(id, request))).ToActionResult();

    [HttpPost("{id:guid}/variants")]
    public async Task<IActionResult> CreateVariant(Guid id, [FromBody] CreateVariantRequest request)
        => (await _mediator.Send(new CreateVariantCommand(id, request))).ToActionResult();

    [HttpPut("{id:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> UpdateVariant(Guid id, Guid variantId, [FromBody] UpdateVariantRequest request)
        => (await _mediator.Send(new UpdateVariantCommand(id, variantId, request))).ToActionResult();

    // Price history per currency, newest first.
    [HttpGet("{id:guid}/variants/{variantId:guid}/prices")]
    public async Task<IActionResult> GetVariantPrices(Guid id, Guid variantId, [FromQuery] SearchCriteriaVariantPriceRequest request)
        => (await _mediator.Send(new GetVariantPricesQuery(id, variantId, request))).ToActionResult();

    // Closes the current price in that currency and opens this one; other currencies are untouched.
    [HttpPost("{id:guid}/variants/{variantId:guid}/prices")]
    public async Task<IActionResult> SetVariantPrice(Guid id, Guid variantId, [FromBody] SetVariantPriceRequest request)
        => (await _mediator.Send(new SetVariantPriceCommand(id, variantId, request))).ToActionResult();

    // Stops selling the variant in that currency: its current price there is closed, with no new one.
    [HttpDelete("{id:guid}/variants/{variantId:guid}/prices/{currencyId:guid}")]
    public async Task<IActionResult> RemoveVariantPrice(Guid id, Guid variantId, Guid currencyId)
        => (await _mediator.Send(new RemoveVariantPriceCommand(id, variantId, currencyId))).ToActionResult();
}
