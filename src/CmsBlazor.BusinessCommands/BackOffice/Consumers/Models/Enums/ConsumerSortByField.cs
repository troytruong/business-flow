using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerSortByField
{
    FullName = 1,
    Email,
    CreatedDate,
    ModifiedDate
}
