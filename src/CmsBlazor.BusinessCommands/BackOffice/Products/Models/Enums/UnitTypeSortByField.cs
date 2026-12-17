using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UnitTypeSortByField
{
    Code,
    Name,
    CreatedDate,
    ModifiedDate
}
