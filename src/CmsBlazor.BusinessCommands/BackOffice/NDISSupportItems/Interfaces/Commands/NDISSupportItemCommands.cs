using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;

public record CreateNDISSupportItemCommand(CreateNDISSupportItemRequest Request) : IRequest<NDISSupportItemResponse>;

public record UpdateNDISSupportItemCommand(Guid Id, UpdateNDISSupportItemRequest Request) : IRequest<NDISSupportItemResponse>;

public record DeleteNDISSupportItemCommand(Guid Id) : IRequest<NDISSupportItemResponse>;
