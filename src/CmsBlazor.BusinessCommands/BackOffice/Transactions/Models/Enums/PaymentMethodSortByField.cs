using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethodSortByField
{
    DisplayName,
    CreatedDate,
    ModifiedDate
}
