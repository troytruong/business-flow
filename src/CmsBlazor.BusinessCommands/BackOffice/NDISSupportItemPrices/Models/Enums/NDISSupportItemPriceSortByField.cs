using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemPriceSortByField
{
    Jurisdiction,
    PriceLimit,
    CreatedDate,
    ModifiedDate
}
