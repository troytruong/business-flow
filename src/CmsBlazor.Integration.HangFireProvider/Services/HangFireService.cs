using Hangfire;
using Hangfire.Common;
using Hangfire.Storage;
using CmsBlazor.Integration.HangFireProvider.Interfaces;
using CmsBlazor.Integration.HangFireProvider.Models;

namespace CmsBlazor.Integration.HangFireProvider.Services;

public sealed class HangFireService : IHangFireService
{
    private const string DefaultQueue = "default";

    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IRecurringJobManager _recurringJobManager;

    public HangFireService(IBackgroundJobClient backgroundJobClient, IRecurringJobManager recurringJobManager)
    {
        _backgroundJobClient = backgroundJobClient;
        _recurringJobManager = recurringJobManager;
    }

    public HangFireOverviewResult GetOverview()
    {
        var stats = JobStorage.Current.GetMonitoringApi().GetStatistics();
        return new HangFireOverviewResult
        {
            Servers = stats.Servers,
            Queues = stats.Queues,
            Enqueued = stats.Enqueued,
            Scheduled = stats.Scheduled,
            Processing = stats.Processing,
            Succeeded = stats.Succeeded,
            Failed = stats.Failed,
            Deleted = stats.Deleted,
            Recurring = stats.Recurring
        };
    }

    public IReadOnlyList<RecurringJobResult> GetRecurringJobs()
    {
        using var connection = JobStorage.Current.GetConnection();
        return connection.GetRecurringJobs()
            .Select(dto => new RecurringJobResult
            {
                Id = dto.Id,
                MethodName = DescribeJob(dto.Job, dto.LoadException),
                Cron = dto.Cron,
                Queue = dto.Queue,
                CreatedAt = dto.CreatedAt,
                NextExecution = dto.NextExecution,
                LastExecution = dto.LastExecution,
                LastJobState = dto.LastJobState,
                Removed = dto.Removed
            })
            .ToList();
    }

    public IReadOnlyList<HangFireJobResult> GetJobs(HangFireJobState state, int from, int count)
    {
        var monitoringApi = JobStorage.Current.GetMonitoringApi();
        return state switch
        {
            HangFireJobState.Enqueued => monitoringApi.EnqueuedJobs(DefaultQueue, from, count)
                .Select(kv => Map(kv.Key, HangFireJobState.Enqueued, kv.Value.Job, kv.Value.LoadException, kv.Value.EnqueuedAt))
                .ToList(),
            HangFireJobState.Scheduled => monitoringApi.ScheduledJobs(from, count)
                .Select(kv => Map(kv.Key, HangFireJobState.Scheduled, kv.Value.Job, kv.Value.LoadException, kv.Value.EnqueueAt))
                .ToList(),
            HangFireJobState.Processing => monitoringApi.ProcessingJobs(from, count)
                .Select(kv => Map(kv.Key, HangFireJobState.Processing, kv.Value.Job, kv.Value.LoadException, kv.Value.StartedAt))
                .ToList(),
            HangFireJobState.Succeeded => monitoringApi.SucceededJobs(from, count)
                .Select(kv => Map(kv.Key, HangFireJobState.Succeeded, kv.Value.Job, kv.Value.LoadException, kv.Value.SucceededAt))
                .ToList(),
            HangFireJobState.Failed => monitoringApi.FailedJobs(from, count)
                .Select(kv => Map(kv.Key, HangFireJobState.Failed, kv.Value.Job, kv.Value.LoadException, kv.Value.FailedAt, kv.Value.ExceptionType, kv.Value.ExceptionMessage))
                .ToList(),
            HangFireJobState.Deleted => monitoringApi.DeletedJobs(from, count)
                .Select(kv => Map(kv.Key, HangFireJobState.Deleted, kv.Value.Job, kv.Value.LoadException, kv.Value.DeletedAt))
                .ToList(),
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "Unsupported Hangfire job state.")
        };
    }

    public bool TriggerRecurringJob(string recurringJobId)
    {
        if (!RecurringJobExists(recurringJobId))
        {
            return false;
        }

        _recurringJobManager.Trigger(recurringJobId);
        return true;
    }

    public bool RemoveRecurringJob(string recurringJobId)
    {
        if (!RecurringJobExists(recurringJobId))
        {
            return false;
        }

        _recurringJobManager.RemoveIfExists(recurringJobId);
        return true;
    }

    // BackgroundJobClientExtensions.Requeue/.Delete change a job's state via
    // IBackgroundJobClient.ChangeState, which wraps ANY failure -- including "no such job" -- in a
    // BackgroundJobClientException instead of returning false, so the caller can't tell "not found"
    // apart from a genuine failure without a job-exists check first (confirmed by reading
    // Hangfire.Core's BackgroundJobClient.ChangeState source: it catches/rethrows rather than
    // swallowing). Checking existence up front keeps this method's false-if-not-found contract
    // real instead of letting a nonexistent job id surface as an unhandled exception.
    public bool RequeueJob(string jobId)
    {
        if (!JobExists(jobId))
        {
            return false;
        }

        return _backgroundJobClient.Requeue(jobId);
    }

    public bool DeleteJob(string jobId)
    {
        if (!JobExists(jobId))
        {
            return false;
        }

        return _backgroundJobClient.Delete(jobId);
    }

    private static bool JobExists(string jobId)
    {
        using var connection = JobStorage.Current.GetConnection();
        return connection.GetJobData(jobId) != null;
    }

    // GetRecurringJobs(ids) always returns one DTO per requested id, even for an id with no
    // matching hash in storage -- Hangfire.Core's GetRecurringJobDtos adds a placeholder
    // { Id = id, Removed = true } instead of omitting it (confirmed by decompiling
    // Hangfire.Storage.StorageConnectionExtensions). A plain Count > 0 check is therefore always
    // true regardless of whether the job actually exists; Removed distinguishes the two.
    private static bool RecurringJobExists(string recurringJobId)
    {
        using var connection = JobStorage.Current.GetConnection();
        var jobs = connection.GetRecurringJobs([recurringJobId]);
        return jobs.Count > 0 && !jobs[0].Removed;
    }

    private static HangFireJobResult Map(
        string jobId,
        HangFireJobState state,
        Job job,
        JobLoadException loadException,
        DateTime? stateChangedAt,
        string exceptionType = null,
        string exceptionMessage = null)
    {
        return new HangFireJobResult
        {
            JobId = jobId,
            State = state.ToString(),
            MethodName = DescribeJob(job, loadException),
            StateChangedAt = stateChangedAt,
            ExceptionType = exceptionType,
            ExceptionMessage = exceptionMessage
        };
    }

    // Job.ToString() renders "Type.Method"; the underlying type/method can fail to resolve (e.g.
    // renamed/removed since the job was scheduled), in which case Job is null and LoadException is set.
    private static string DescribeJob(Job job, JobLoadException loadException)
        => loadException == null ? job?.ToString() : null;
}
