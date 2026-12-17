using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProductSortByField
{
    Code,
    Name,
    CreatedDate,
    ModifiedDate
}
