using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One append-only entry in a TransactionEntity's lifecycle -- a row is inserted when the
// transaction is created and again on every status change, never updated in place. The parent
// transaction's own Status is just the latest of these, kept there so reading "where is this
// transaction now" never has to sort the ledger (same reasoning as
// CreditEntity.Balance over CreditHistoryEntity).
public class TransactionHistoryEntity : BaseEntity
{
    public Guid TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; }

    public TransactionStatus Status { get; set; }

    // Snapshotted alongside Status because a transaction's type can legitimately differ from the
    // one it was opened with (a Paid that becomes a Refund), and this ledger has to say which type
    // was in force at each step rather than re-reading today's value off the parent.
    public TransactionType TransactionType { get; set; }
}
