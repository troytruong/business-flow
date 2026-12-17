namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors NDISSupportCatalogueImportItemResult.
public sealed class NDISSupportCatalogueImportDto
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;

    // "Pending" | "Processing" | "Completed" | "Failed" -- NDISSupportCatalogueImportStatus.
    public string Status { get; set; } = string.Empty;
    public int TotalRowCount { get; set; }
    public int SucceededRowCount { get; set; }
    public int FailedRowCount { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
