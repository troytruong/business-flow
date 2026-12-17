using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum VariantPriceSortByField
{
    EffectiveFrom,
    Amount,
    CreatedDate,
    ModifiedDate
}
