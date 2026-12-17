using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCatalogueImportStatus
{
    [Description("Pending")]
    Pending,
    [Description("Processing")]
    Processing,
    [Description("Completed")]
    Completed,
    [Description("Failed")]
    Failed
}
