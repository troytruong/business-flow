using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;

public record CreatePageCommand(CreatePageRequest Request) : IRequest<PageResponse>;

public record UpdatePageCommand(Guid Id, UpdatePageRequest Request) : IRequest<PageResponse>;

public record DeletePageCommand(Guid Id) : IRequest<PageResponse>;
