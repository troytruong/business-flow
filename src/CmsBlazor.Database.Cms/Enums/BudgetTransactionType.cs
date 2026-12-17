using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Direction of a BudgetHistoryEntity row -- Amount itself is always stored positive, the
// direction it moved the balance comes from this alone. Mirrors CreditTransactionType, kept as
// its own type so each ledger's column is typed by its own enum.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BudgetTransactionType
{
    Incoming,
    Outgoing
}
