using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One append-only ledger entry for a credit balance -- every change inserts a new row here instead
// of mutating an old one, so CreditEntity.Balance can always be reconstructed/audited from this
// table if it's ever in doubt. Related to its owning CreditEntity via CreditId (a real FK, unlike
// the consumer-consent history tables, which relate straight back to the consumer instead of to a
// "current state" row); the owner itself is on that row.
public class CreditHistoryEntity : BaseEntity
{
    public Guid CreditId { get; set; }
    public CreditEntity Credit { get; set; }

    // The TransactionEntity that caused this movement -- ALWAYS one (a real foreign key): a
    // consumer's credits only ever move through a transaction, never a manual adjustment.
    public Guid TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; }

    public CreditTransactionType TransactionType { get; set; }

    // Always positive -- direction comes from TransactionType, never from this value's sign.
    public decimal Amount { get; set; }

    // Balance snapshot immediately AFTER this transaction was applied -- lets the history log be
    // read on its own (e.g. an export) without recomputing a running total from every prior row.
    public decimal BalanceAfter { get; set; }

    public string Reason { get; set; } = string.Empty;
}
