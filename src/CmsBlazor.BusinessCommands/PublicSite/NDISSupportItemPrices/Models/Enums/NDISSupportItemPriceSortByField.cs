using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemPriceSortByField
{
    Jurisdiction,
    PriceLimit,
    CreatedDate,
    ModifiedDate
}
