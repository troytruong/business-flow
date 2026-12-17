namespace CmsBlazor.Integration.HangFireProvider.Models;

// Maps 1:1 onto Hangfire.Storage.Monitoring.StatisticsDto — the counts behind the Hangfire dashboard's own overview page.
public sealed class HangFireOverviewResult
{
    public long Servers { get; set; }
    public long Queues { get; set; }
    public long Enqueued { get; set; }
    public long Scheduled { get; set; }
    public long Processing { get; set; }
    public long Succeeded { get; set; }
    public long Failed { get; set; }
    public long Deleted { get; set; }
    public long Recurring { get; set; }
}
