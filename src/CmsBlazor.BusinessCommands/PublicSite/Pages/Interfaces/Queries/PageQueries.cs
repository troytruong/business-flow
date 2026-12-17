using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Requests;
using CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Interfaces.Queries;

public record GetPageByIdQuery(Guid Id) : IRequest<PageResponse>;

public record GetPagesQuery(SearchCriteriaPageRequest CriteriaRequest) : IRequest<PagePaginatedResponse>;
