using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionSortByField
{
    Amount,
    CreatedDate,
    ModifiedDate
}
