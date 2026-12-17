using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Queries;

public record GetUserByIdQuery(Guid Id) : IRequest<UserResponse>;

public record GetUsersQuery(SearchCriteriaUserRequest CriteriaRequest) : IRequest<UserPaginatedResponse>;
