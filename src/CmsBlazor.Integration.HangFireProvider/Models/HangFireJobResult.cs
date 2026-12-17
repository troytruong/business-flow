namespace CmsBlazor.Integration.HangFireProvider.Models;

// Normalizes the several per-state Hangfire DTOs (EnqueuedJobDto, ScheduledJobDto, ProcessingJobDto,
// SucceededJobDto, FailedJobDto, DeletedJobDto) into one shape for GetJobs(state, from, count).
public sealed class HangFireJobResult
{
    public string JobId { get; set; }

    public string State { get; set; }

    // Human-readable "Type.Method"; null if the underlying job type/method no longer resolves.
    public string MethodName { get; set; }

    // The state-specific timestamp: EnqueuedAt / EnqueueAt / StartedAt / SucceededAt / FailedAt / DeletedAt.
    public DateTime? StateChangedAt { get; set; }

    // Populated only when State == Failed.
    public string ExceptionType { get; set; }
    public string ExceptionMessage { get; set; }
}
