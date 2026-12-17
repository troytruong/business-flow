using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// "Process now": the same run the recurring CampaignProcessor makes, inline, answering with what it
// did -- for admins who don't want to wait a minute, and how the E2E tests drive the engine
// deterministically. Safe beside a scheduled run (see CampaignEngine).
public class RunCampaignsCommandHandler : IRequestHandler<RunCampaignsCommand, CampaignRunResponse>
{
    private readonly CampaignEngine _engine;
    private readonly ILogger<RunCampaignsCommandHandler> _logger;

    public RunCampaignsCommandHandler(CampaignEngine engine, ILogger<RunCampaignsCommandHandler> logger)
    {
        _engine = engine;
        _logger = logger;
    }

    public async Task<CampaignRunResponse> Handle(RunCampaignsCommand command, CancellationToken cancellationToken)
    {
        var response = new CampaignRunResponse();
        try
        {
            response.Data = await _engine.RunAsync(cancellationToken);
            return response.Ok("Operation successful.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RunCampaignsCommand");
            return response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
