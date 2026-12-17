using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MyPaymentMethodSortByField
{
    DisplayName,
    CreatedDate,
    ModifiedDate
}
