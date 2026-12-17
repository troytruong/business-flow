using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MyCreditHistorySortByField
{
    Amount,
    CreatedDate,
    ModifiedDate
}
