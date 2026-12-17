using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;

public sealed class EstimationExportItemResult : BaseItemResult<EstimationExportItemResult>
{
    public Guid EstimationId { get; set; }
    public EstimationExportStatus Status { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }
    public string ErrorMessage { get; set; }
}
