namespace CmsBlazor.Integration.HangFireProvider.Models;

public enum HangFireJobState
{
    Enqueued,
    Scheduled,
    Processing,
    Succeeded,
    Failed,
    Deleted
}
