namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Responses.DTOs;

// One step in a transaction's lifecycle -- see TransactionHistoryEntity. Not a BaseItemResult:
// these are only ever read as a list hanging off their transaction, never addressed by their own id.
public sealed class TransactionHistoryItemResult
{
    public string Status { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}
