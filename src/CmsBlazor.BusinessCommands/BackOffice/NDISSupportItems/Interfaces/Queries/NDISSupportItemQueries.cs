using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Queries;

public record GetNDISSupportItemsQuery(SearchCriteriaNDISSupportItemRequest CriteriaRequest) : IRequest<NDISSupportItemPaginatedResponse>;

public record GetNDISSupportItemByIdQuery(Guid Id) : IRequest<NDISSupportItemResponse>;
