using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Whether a PaymentMethodEntity may back a new TransactionPaymentEntity. Distinct from
// ISoftDeletable.IsDeleted: Inactive is a reversible "don't use this right now", deletion is not.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PaymentMethodStatus
{
    Active,
    Inactive
}
