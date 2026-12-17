using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Responses.DTOs;

// A back-office account's budget: a balance per currency it holds -- exactly the currencies its
// owner has added, zero until money arrives. A new account's budget holds none yet.
public sealed class BudgetItemResult
{
    public Guid OwnerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public List<BudgetBalanceItemResult> Balances { get; set; } = [];
}

public sealed class BudgetBalanceItemResult
{
    public string CurrencyCode { get; set; } = string.Empty;
    public string CurrencyName { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = string.Empty;

    // False once an admin deactivates the currency: the budget keeps it, but can't take deposits in it.
    public bool CurrencyIsActive { get; set; }

    public decimal Balance { get; set; }

    // Held for the owner's own pending transactions -- part of Balance, but already promised.
    public decimal Reserved { get; set; }

    // Balance - Reserved: what the owner can spend right now.
    public decimal Available { get; set; }

    // The owner can remove the currency from their budget: nothing in it, nothing held, and no
    // deposit into it still open.
    public bool CanRemove { get; set; }
}

// One row of a budget's append-only ledger.
public sealed class BudgetHistoryItemResult : BaseItemResult<BudgetHistoryItemResult>
{
    // The transaction that moved this money -- every movement has one.
    public Guid TransactionId { get; set; }

    public string CurrencyCode { get; set; } = string.Empty;

    // "Incoming" or "Outgoing".
    public string TransactionType { get; set; } = string.Empty;

    // Always positive, in CurrencyCode.
    public decimal Amount { get; set; }

    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}
