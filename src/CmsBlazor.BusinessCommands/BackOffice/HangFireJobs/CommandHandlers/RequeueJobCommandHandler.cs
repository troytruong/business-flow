using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Models.Responses;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.CommandHandlers;

public class RequeueJobCommandHandler : IRequestHandler<RequeueJobCommand, HangFireActionResponse>
{
    private readonly IHangFireService _hangFireProvider;
    private readonly ILogger<RequeueJobCommandHandler> _logger;

    public RequeueJobCommandHandler(IHangFireService hangFireProvider, ILogger<RequeueJobCommandHandler> logger)
    {
        _hangFireProvider = hangFireProvider;
        _logger = logger;
    }

    public Task<HangFireActionResponse> Handle(RequeueJobCommand command, CancellationToken cancellationToken)
    {
        var response = new HangFireActionResponse();
        try
        {
            var found = _hangFireProvider.RequeueJob(command.JobId);
            if (!found)
            {
                return Task.FromResult(response.Fail("Job not found.", HangFireCommandHandlerErrorCodes.NotFound));
            }

            return Task.FromResult(response.Ok("Job requeued."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RequeueJobCommand for {JobId}", command.JobId);
            return Task.FromResult(response.Fail("An error occurred while processing the request.", HangFireCommandHandlerErrorCodes.InternalError));
        }
    }
}
