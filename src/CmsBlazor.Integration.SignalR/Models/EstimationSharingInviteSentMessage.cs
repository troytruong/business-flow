namespace CmsBlazor.Integration.SignalR.Models;

// The payload sent over "EstimationSharingInviteSent". Deliberately plain strings/primitives
// -- same reasoning as EstimationExportStatusChangedMessage: this project has no dependency on
// Database.Cms. Status is a string (not a bool) even though EstimationSharingInviteProcessor
// only ever sends "Sent" today (a genuine send failure is left to Hangfire's automatic-retry
// filter rather than surfaced here -- see that processor's own comment), so a future terminal
// "Failed" state can be added without changing this payload's shape.
public sealed class EstimationSharingInviteSentMessage
{
    public Guid EstimationId { get; set; }
    public Guid SharedConsumerId { get; set; }
    public string ConsumerEmail { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
