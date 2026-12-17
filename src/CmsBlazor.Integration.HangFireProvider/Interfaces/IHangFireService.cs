using CmsBlazor.Integration.HangFireProvider.Models;

namespace CmsBlazor.Integration.HangFireProvider.Interfaces;

// Wraps Hangfire's static JobStorage/monitoring API and the DI-registered IBackgroundJobClient/
// IRecurringJobManager behind one seam, so BusinessCommands depends on this interface rather than
// the Hangfire package directly.
public interface IHangFireService
{
    HangFireOverviewResult GetOverview();

    IReadOnlyList<RecurringJobResult> GetRecurringJobs();

    // Only the "default" queue is used anywhere in this codebase, so Enqueued reads that queue;
    // every other state takes from/count only, matching IMonitoringApi's own per-state methods.
    IReadOnlyList<HangFireJobResult> GetJobs(HangFireJobState state, int from, int count);

    // False if the recurring job id doesn't exist.
    bool TriggerRecurringJob(string recurringJobId);

    // False if the recurring job id doesn't exist.
    bool RemoveRecurringJob(string recurringJobId);

    // False if the job id doesn't exist.
    bool RequeueJob(string jobId);

    // False if the job id doesn't exist.
    bool DeleteJob(string jobId);
}
