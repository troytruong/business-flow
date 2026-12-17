using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PageSortByField
{
    Title,
    CreatedDate,
    ModifiedDate
}