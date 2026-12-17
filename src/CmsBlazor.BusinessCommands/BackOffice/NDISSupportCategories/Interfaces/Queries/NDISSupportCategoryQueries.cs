using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Queries;

public record GetNDISSupportCategoriesQuery(SearchCriteriaNDISSupportCategoryRequest CriteriaRequest) : IRequest<NDISSupportCategoryPaginatedResponse>;

public record GetNDISSupportCategoryByIdQuery(Guid Id) : IRequest<NDISSupportCategoryResponse>;
