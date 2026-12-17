using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;

public record CreateNDISSupportCategoryCommand(CreateNDISSupportCategoryRequest Request) : IRequest<NDISSupportCategoryResponse>;

public record UpdateNDISSupportCategoryCommand(Guid Id, UpdateNDISSupportCategoryRequest Request) : IRequest<NDISSupportCategoryResponse>;

public record DeleteNDISSupportCategoryCommand(Guid Id) : IRequest<NDISSupportCategoryResponse>;
