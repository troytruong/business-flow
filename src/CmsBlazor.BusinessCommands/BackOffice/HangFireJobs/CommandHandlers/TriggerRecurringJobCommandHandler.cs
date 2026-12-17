using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.CommandHandlers;

public class TriggerRecurringJobCommandHandler : IRequestHandler<TriggerRecurringJobCommand, HangFireActionResponse>
{
    private readonly IHangFireService _hangFireProvider;
    private readonly ILogger<TriggerRecurringJobCommandHandler> _logger;

    public TriggerRecurringJobCommandHandler(IHangFireService hangFireProvider, ILogger<TriggerRecurringJobCommandHandler> logger)
    {
        _hangFireProvider = hangFireProvider;
        _logger = logger;
    }

    public Task<HangFireActionResponse> Handle(TriggerRecurringJobCommand command, CancellationToken cancellationToken)
    {
        var response = new HangFireActionResponse();
        try
        {
            var found = _hangFireProvider.TriggerRecurringJob(command.RecurringJobId);
            if (!found)
            {
                return Task.FromResult(response.Fail("Recurring job not found.", HangFireCommandHandlerErrorCodes.NotFound));
            }

            return Task.FromResult(response.Ok("Recurring job triggered."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling TriggerRecurringJobCommand for {RecurringJobId}", command.RecurringJobId);
            return Task.FromResult(response.Fail("An error occurred while processing the request.", HangFireCommandHandlerErrorCodes.InternalError));
        }
    }
}
