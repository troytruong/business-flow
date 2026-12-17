using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Queries;

public record GetPageByIdQuery(Guid Id) : IRequest<PageResponse>;

public record GetPagesQuery(SearchCriteriaPageRequest CriteriaRequest) : IRequest<PagePaginatedResponse>;
