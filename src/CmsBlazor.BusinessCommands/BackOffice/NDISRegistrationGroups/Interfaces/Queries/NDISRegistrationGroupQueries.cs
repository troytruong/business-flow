using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Queries;

public record GetNDISRegistrationGroupsQuery(SearchCriteriaNDISRegistrationGroupRequest CriteriaRequest) : IRequest<NDISRegistrationGroupPaginatedResponse>;

public record GetNDISRegistrationGroupByIdQuery(Guid Id) : IRequest<NDISRegistrationGroupResponse>;
