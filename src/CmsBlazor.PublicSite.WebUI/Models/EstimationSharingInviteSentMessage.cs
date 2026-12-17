namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.Integration.SignalR.Models.EstimationSharingInviteSentMessage -- this app
// has zero project references to backend code (see CLAUDE.md), so this is a local, hand-kept-in-
// sync copy, same convention as EstimationExportStatusChangedMessage. Deserialized by
// EstimationExportRealtimeClient's HubConnection.On<T>(...) on the same connection that message
// already uses.
public sealed class EstimationSharingInviteSentMessage
{
    public Guid EstimationId { get; set; }
    public Guid SharedConsumerId { get; set; }
    public string ConsumerEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
