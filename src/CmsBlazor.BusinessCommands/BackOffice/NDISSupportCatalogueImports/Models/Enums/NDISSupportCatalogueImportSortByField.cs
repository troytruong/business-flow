using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportCatalogueImportSortByField
{
    FileName,
    Status,
    CreatedDate,
    ModifiedDate
}
