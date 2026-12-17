using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;

public record CreateCurrencyCommand(CreateCurrencyRequest Request) : IRequest<CurrencyResponse>;
public record UpdateCurrencyCommand(Guid Id, UpdateCurrencyRequest Request) : IRequest<CurrencyResponse>;

public record CreateUnitTypeCommand(CreateUnitTypeRequest Request) : IRequest<UnitTypeResponse>;
public record UpdateUnitTypeCommand(Guid Id, UpdateUnitTypeRequest Request) : IRequest<UnitTypeResponse>;

public record CreateProductTypeCommand(CreateProductTypeRequest Request) : IRequest<ProductTypeResponse>;
public record UpdateProductTypeCommand(Guid Id, UpdateProductTypeRequest Request) : IRequest<ProductTypeResponse>;

public record CreateAttributeCommand(CreateAttributeRequest Request) : IRequest<AttributeResponse>;
public record UpdateAttributeCommand(Guid Id, UpdateAttributeRequest Request) : IRequest<AttributeResponse>;

// Every product/variant/price change answers with the whole product, so the caller always sees
// the result in context.
public record CreateProductCommand(CreateProductRequest Request) : IRequest<ProductResponse>;
public record UpdateProductCommand(Guid Id, UpdateProductRequest Request) : IRequest<ProductResponse>;
public record AssignProductAttributeCommand(Guid ProductId, AssignProductAttributeRequest Request) : IRequest<ProductResponse>;
public record RemoveProductAttributeCommand(Guid ProductId, Guid AttributeId) : IRequest<ProductResponse>;
public record CreateVariantCommand(Guid ProductId, CreateVariantRequest Request) : IRequest<ProductResponse>;
public record UpdateVariantCommand(Guid ProductId, Guid VariantId, UpdateVariantRequest Request) : IRequest<ProductResponse>;

// Closes the variant's current price in that currency and opens a new one -- a price is never edited in place.
public record SetVariantPriceCommand(Guid ProductId, Guid VariantId, SetVariantPriceRequest Request) : IRequest<ProductResponse>;

// Stops selling the variant in one currency: its current price there is closed, with no new one. Its
// prices in other currencies are untouched.
public record RemoveVariantPriceCommand(Guid ProductId, Guid VariantId, Guid CurrencyId) : IRequest<ProductResponse>;
