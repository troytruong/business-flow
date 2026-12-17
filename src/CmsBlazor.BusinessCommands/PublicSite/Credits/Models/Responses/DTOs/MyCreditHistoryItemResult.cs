using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;

// One row of the calling consumer's credit ledger.
public sealed class MyCreditHistoryItemResult : BaseItemResult<MyCreditHistoryItemResult>
{
    // The transaction that moved these credits (a credit sale, or an estimation purchase) -- every
    // movement has one.
    public Guid TransactionId { get; set; }

    // "Incoming" or "Outgoing".
    public string TransactionType { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}
