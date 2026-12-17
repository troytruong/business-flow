using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FileSortByField
{
    FileName,
    SizeInBytes,
    CreatedDate,
    ModifiedDate
}
