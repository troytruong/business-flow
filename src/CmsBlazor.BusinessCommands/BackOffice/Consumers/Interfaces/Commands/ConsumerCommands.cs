using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;

public record CreateConsumerCommand(CreateConsumerRequest Request) : IRequest<ConsumerResponse>;

public record UpdateConsumerCommand(Guid Id, UpdateConsumerRequest Request) : IRequest<ConsumerResponse>;

public record DeleteConsumerCommand(Guid Id) : IRequest<ConsumerResponse>;

public record ResetConsumerPasswordCommand(Guid Id, ResetConsumerPasswordRequest Request) : IRequest<ConsumerResponse>;

public record SetConsumerRoleCommand(Guid Id, SetConsumerRoleRequest Request) : IRequest<ConsumerResponse>;
