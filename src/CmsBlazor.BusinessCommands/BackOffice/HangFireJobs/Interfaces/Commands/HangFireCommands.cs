using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using MediatR;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Commands;

public record TriggerRecurringJobCommand(string RecurringJobId) : IRequest<HangFireActionResponse>;

public record RemoveRecurringJobCommand(string RecurringJobId) : IRequest<HangFireActionResponse>;

public record RequeueJobCommand(string JobId) : IRequest<HangFireActionResponse>;

public record DeleteJobCommand(string JobId) : IRequest<HangFireActionResponse>;
