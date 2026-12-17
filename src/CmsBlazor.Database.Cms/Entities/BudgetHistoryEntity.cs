using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One append-only ledger entry for one currency of a budget, written whenever money actually moves
// in or out -- a settled transaction, never a hold. Same shape as CreditHistoryEntity; the owner and
// the currency are on the BudgetEntity row.
public class BudgetHistoryEntity : BaseEntity
{
    public Guid BudgetId { get; set; }
    public BudgetEntity Budget { get; set; }

    // The TransactionEntity that caused this movement -- ALWAYS one (a real foreign key): money only
    // enters a budget through its owner's deposit and only leaves it through a transaction.
    public Guid TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; }

    public BudgetTransactionType TransactionType { get; set; }

    // Money, in the budget's currency. Always positive -- direction comes from TransactionType,
    // never from this value's sign.
    public decimal Amount { get; set; }

    // Balance snapshot immediately AFTER this row was applied, re-read from the database rather
    // than computed, so the ledger reads on its own without recomputing a running total.
    public decimal BalanceAfter { get; set; }

    public string Reason { get; set; } = string.Empty;
}
