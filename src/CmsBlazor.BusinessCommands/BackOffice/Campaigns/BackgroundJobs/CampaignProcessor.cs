using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.BackgroundJobs;

// The recurring campaign run (id "campaign-processor", schedule Campaigns:ProcessorCron, every
// minute by default; "never" switches it off): closes ended campaigns, discovers registrations,
// evaluates them against every campaign's rules and pays out what's owed -- see CampaignEngine.
//
// [Queue("default")] keeps it on BackOffice.WebApi's Hangfire server, the only host that registers
// it and can read cms_consumer. [DisableConcurrentExecution] stops two scheduled runs overlapping;
// "Process now" can still run beside one, which the engine's gates make safe. Registered in
// Program.cs (AddScoped) so Hangfire's activator can resolve it; no CancellationToken parameter.
[Queue("default")]
[DisableConcurrentExecution(timeoutInSeconds: 600)]
public sealed class CampaignProcessor
{
    public const string RecurringJobId = "campaign-processor";

    private readonly CampaignEngine _engine;
    private readonly ILogger<CampaignProcessor> _logger;

    public CampaignProcessor(CampaignEngine engine, ILogger<CampaignProcessor> logger)
    {
        _engine = engine;
        _logger = logger;
    }

    public async Task ProcessAsync()
    {
        var result = await _engine.RunAsync(CancellationToken.None);
        if (result.ClosedCampaigns + result.DiscoveredEvents + result.EvaluatedEvents + result.GrantedRedemptions > 0)
        {
            _logger.LogInformation(
                "Campaign run: {Closed} closed, {Discovered} discovered, {Evaluated} evaluated, {Issued} issued, {Declined} declined, {Granted} paid, {Pending} still pending.",
                result.ClosedCampaigns, result.DiscoveredEvents, result.EvaluatedEvents,
                result.IssuedRedemptions, result.DeclinedRedemptions, result.GrantedRedemptions, result.PendingRedemptions);
        }
    }
}
