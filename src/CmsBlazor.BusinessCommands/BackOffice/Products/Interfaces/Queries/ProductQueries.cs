using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;

public record GetCurrenciesQuery(SearchCriteriaCurrencyRequest CriteriaRequest) : IRequest<CurrencyPaginatedResponse>;
public record GetCurrencyByIdQuery(Guid Id) : IRequest<CurrencyResponse>;

public record GetUnitTypesQuery(SearchCriteriaUnitTypeRequest CriteriaRequest) : IRequest<UnitTypePaginatedResponse>;
public record GetUnitTypeByIdQuery(Guid Id) : IRequest<UnitTypeResponse>;

public record GetProductTypesQuery(SearchCriteriaProductTypeRequest CriteriaRequest) : IRequest<ProductTypePaginatedResponse>;
public record GetProductTypeByIdQuery(Guid Id) : IRequest<ProductTypeResponse>;

public record GetAttributesQuery(SearchCriteriaAttributeRequest CriteriaRequest) : IRequest<AttributePaginatedResponse>;
public record GetAttributeByIdQuery(Guid Id) : IRequest<AttributeResponse>;

public record GetProductsQuery(SearchCriteriaProductRequest CriteriaRequest) : IRequest<ProductPaginatedResponse>;
public record GetProductByIdQuery(Guid Id) : IRequest<ProductResponse>;

public record GetVariantsQuery(Guid ProductId, SearchCriteriaVariantRequest CriteriaRequest) : IRequest<VariantPaginatedResponse>;

// A variant's price history, newest first unless asked otherwise.
public record GetVariantPricesQuery(Guid ProductId, Guid VariantId, SearchCriteriaVariantPriceRequest CriteriaRequest) : IRequest<VariantPricePaginatedResponse>;
