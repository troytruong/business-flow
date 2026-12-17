namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.Integration.SignalR.Models.EstimationExportStatusChangedMessage -- this app
// has zero project references to backend code (see CLAUDE.md), so this is a local, hand-kept-in-
// sync copy, same convention as every other DTO in this Models folder. Deserialized by
// EstimationExportRealtimeClient's HubConnection.On<T>(...), which matches JSON property names
// case-insensitively the same way HttpClient's ReadFromJsonAsync does elsewhere in this app.
public sealed class EstimationExportStatusChangedMessage
{
    public Guid EstimationId { get; set; }
    public Guid ExportId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}
