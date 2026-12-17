using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Queries;

public record GetNDISSupportItemPricesQuery(SearchCriteriaNDISSupportItemPriceRequest CriteriaRequest) : IRequest<NDISSupportItemPricePaginatedResponse>;

public record GetNDISSupportItemPriceByIdQuery(Guid Id) : IRequest<NDISSupportItemPriceResponse>;
