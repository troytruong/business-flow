using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Direction of a CreditHistoryEntity row -- Amount itself is always stored positive, the
// direction it moved the balance comes from this alone.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CreditTransactionType
{
    Incoming,
    Outgoing
}
