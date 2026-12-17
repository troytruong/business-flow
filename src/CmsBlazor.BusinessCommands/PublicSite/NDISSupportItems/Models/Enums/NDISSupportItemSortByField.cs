using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemSortByField
{
    SupportItemNumber,
    SupportItemName,
    StartDate,
    EndDate,
    CreatedDate,
    ModifiedDate
}
