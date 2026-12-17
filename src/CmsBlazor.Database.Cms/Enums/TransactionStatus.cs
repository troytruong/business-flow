using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Lifecycle of a TransactionEntity, and of the TransactionPaymentEntity settling it -- both use
// this same enum rather than two identical copies.
//
// Legal moves are an explicit map in UpdateTransactionStatusCommandHandler, never an ordinal
// comparison: Pending -> Processing | Completed | Cancelled, Processing -> Completed | Cancelled.
// Completed and Cancelled are terminal. Completing moves the money; cancelling releases the payer's
// hold and moves nothing. Stored as the member name, so member order carries no meaning.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionStatus
{
    Pending,
    Processing,
    Completed,
    Cancelled
}
