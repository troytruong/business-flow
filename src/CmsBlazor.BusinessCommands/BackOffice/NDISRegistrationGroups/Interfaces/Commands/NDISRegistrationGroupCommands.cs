using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;

public record CreateNDISRegistrationGroupCommand(CreateNDISRegistrationGroupRequest Request) : IRequest<NDISRegistrationGroupResponse>;

public record UpdateNDISRegistrationGroupCommand(Guid Id, UpdateNDISRegistrationGroupRequest Request) : IRequest<NDISRegistrationGroupResponse>;

public record DeleteNDISRegistrationGroupCommand(Guid Id) : IRequest<NDISRegistrationGroupResponse>;
