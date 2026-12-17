using CmsBlazor.BusinessCommands.BackOffice.Campaigns.BackgroundJobs;
using Hangfire;

namespace CmsBlazor.BackOffice.WebApi.Extensions;

// BackOffice.WebApi's Hangfire start-up wiring that needs the built app -- recurring jobs are written
// to job storage, so they're registered after the services are.
public static class HangFireProcessorExtensions
{
    // The campaign engine's schedule (Campaigns:ProcessorCron, every minute by default). "never" removes
    // it -- the E2E fixture does, so no background run moves money in the middle of another test.
    public static WebApplication UseCampaignProcessorSchedule(this WebApplication app)
    {
        var campaignCron = app.Configuration["Campaigns:ProcessorCron"];
        var recurringJobs = app.Services.GetRequiredService<IRecurringJobManager>();
        if (string.Equals(campaignCron, "never", StringComparison.OrdinalIgnoreCase))
        {
            recurringJobs.RemoveIfExists(CampaignProcessor.RecurringJobId);
        }
        else
        {
            recurringJobs.AddOrUpdate<CampaignProcessor>(
                CampaignProcessor.RecurringJobId,
                processor => processor.ProcessAsync(),
                string.IsNullOrWhiteSpace(campaignCron) ? Cron.Minutely() : campaignCron);
        }

        return app;
    }
}
