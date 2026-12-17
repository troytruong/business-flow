namespace CmsBlazor.Integration.SignalR.Models;

// The payload sent over "EstimationExportStatusChanged". Deliberately plain strings/primitives,
// not the Database.Cms.Enums.EstimationExportStatus enum -- this project has no dependency on
// Database.Cms (same reasoning as every other CmsBlazor.Integration.* project: a thin, reusable
// leaf library, not something that knows about specific entities). EstimationExportProcessor
// (BusinessCommands, which already references Database.Cms) converts the enum to a string before
// calling IEstimationExportNotifier. FileName/ContentType are only meaningful once Status is
// "Completed" -- included so the WebUI can enable the download button immediately from the push
// alone, without a follow-up GET.
public sealed class EstimationExportStatusChangedMessage
{
    public Guid EstimationId { get; set; }
    public Guid ExportId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}
