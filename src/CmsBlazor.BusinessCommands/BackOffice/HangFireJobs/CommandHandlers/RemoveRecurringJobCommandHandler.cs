using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.CommandHandlers;

public class RemoveRecurringJobCommandHandler : IRequestHandler<RemoveRecurringJobCommand, HangFireActionResponse>
{
    private readonly IHangFireService _hangFireProvider;
    private readonly ILogger<RemoveRecurringJobCommandHandler> _logger;

    public RemoveRecurringJobCommandHandler(IHangFireService hangFireProvider, ILogger<RemoveRecurringJobCommandHandler> logger)
    {
        _hangFireProvider = hangFireProvider;
        _logger = logger;
    }

    public Task<HangFireActionResponse> Handle(RemoveRecurringJobCommand command, CancellationToken cancellationToken)
    {
        var response = new HangFireActionResponse();
        try
        {
            var found = _hangFireProvider.RemoveRecurringJob(command.RecurringJobId);
            if (!found)
            {
                return Task.FromResult(response.Fail("Recurring job not found.", HangFireCommandHandlerErrorCodes.NotFound));
            }

            return Task.FromResult(response.Ok("Recurring job removed."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RemoveRecurringJobCommand for {RecurringJobId}", command.RecurringJobId);
            return Task.FromResult(response.Fail("An error occurred while processing the request.", HangFireCommandHandlerErrorCodes.InternalError));
        }
    }
}
