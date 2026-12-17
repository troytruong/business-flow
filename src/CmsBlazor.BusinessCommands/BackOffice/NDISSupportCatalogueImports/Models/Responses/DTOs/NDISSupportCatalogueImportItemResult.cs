using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs;

public sealed class NDISSupportCatalogueImportItemResult : BaseItemResult<NDISSupportCatalogueImportItemResult>
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public NDISSupportCatalogueImportStatus Status { get; set; }
    public int TotalRowCount { get; set; }
    public int SucceededRowCount { get; set; }
    public int FailedRowCount { get; set; }
    public string ErrorMessage { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
