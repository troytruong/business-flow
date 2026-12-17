using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CurrencySortByField
{
    Code,
    Name,
    CreatedDate,
    ModifiedDate
}
