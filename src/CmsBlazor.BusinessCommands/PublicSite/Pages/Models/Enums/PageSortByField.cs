using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PageSortByField
{
    Title,
    CreatedDate,
    ModifiedDate
}