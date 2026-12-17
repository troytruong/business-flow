using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;

public record CreateUserCommand(CreateUserRequest Request) : IRequest<UserResponse>;

public record UpdateUserCommand(Guid Id, UpdateUserRequest Request) : IRequest<UserResponse>;

public record DeleteUserCommand(Guid Id) : IRequest<UserResponse>;

public record AssignRoleCommand(Guid UserId, AssignRoleRequest Request) : IRequest<UserResponse>;

public record RemoveRoleCommand(Guid UserId, string Role) : IRequest<UserResponse>;
