namespace CmsBlazor.Integration.HangFireProvider.Models;

public sealed class RecurringJobResult
{
    public string Id { get; set; }

    // Human-readable "Type.Method" (Hangfire.Common.Job.ToString()); null if the underlying
    // job type/method no longer resolves (see Removed).
    public string MethodName { get; set; }

    public string Cron { get; set; }
    public string Queue { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? NextExecution { get; set; }
    public DateTime? LastExecution { get; set; }
    public string LastJobState { get; set; }

    // True when Hangfire could not load the job's type/method (e.g. the class was renamed or
    // deleted after the recurring job was scheduled) — MethodName will be null in that case.
    public bool Removed { get; set; }
}
