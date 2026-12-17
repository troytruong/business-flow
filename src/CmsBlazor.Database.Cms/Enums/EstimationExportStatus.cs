using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EstimationExportStatus
{
    Pending,
    Processing,
    Completed,
    Failed
}
