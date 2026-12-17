using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Responses.DTOs;

// This consumer's CURRENT total credit balance -- see CreditEntity. A consumer who has
// never had a credit transaction still gets a 200 here with Balance 0 (Id/CreatedDate default),
// not a 404 -- see GetConsumerCreditQueryHandler. For the full incoming/outgoing ledger, see the
// separate GET .../{id}/credits/history endpoint (ConsumerCreditHistoryItemResult).
public sealed class ConsumerCreditItemResult : BaseItemResult<ConsumerCreditItemResult>
{
    public Guid ConsumerId { get; set; }
    public decimal Balance { get; set; }

    // Held for this consumer's own pending/processing transactions -- still part of Balance, but
    // already promised.
    public decimal Reserved { get; set; }

    // Balance - Reserved: what they can spend or have deducted right now.
    public decimal Available { get; set; }
}
