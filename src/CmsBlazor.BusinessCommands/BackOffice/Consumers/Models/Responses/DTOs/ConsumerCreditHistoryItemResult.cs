using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;

// One row from CreditHistoryEntity -- the full append-only incoming/outgoing ledger for a
// consumer's credit balance. Unlike ConsumerCreditItemResult (the current balance only), every
// past movement stays here even after later ones change the balance further.
public sealed class ConsumerCreditHistoryItemResult : BaseItemResult<ConsumerCreditHistoryItemResult>
{
    // The transaction that moved these credits -- every movement has one.
    public Guid TransactionId { get; set; }

    // "Incoming" or "Outgoing".
    public string TransactionType { get; set; } = string.Empty;

    // Always positive -- see CreditHistoryEntity.Amount.
    public decimal Amount { get; set; }

    public decimal BalanceAfter { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTime ChangedDate { get; set; }
}
