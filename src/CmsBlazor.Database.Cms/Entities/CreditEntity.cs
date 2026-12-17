using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// A party's CURRENT credit balance -- exactly one row per owner, enforced by a unique index on
// (OwnerId, OwnerType) (CmsDbContext). Every settled change is also appended to CreditHistoryEntity,
// so this row stays a fast "current balance" read that never needs to sum the ledger.
//
// The owner is a consumer or a back-office user, named the same way as PaymentMethodEntity's owner:
// OwnerId qualified by OwnerType, with no foreign key -- the owner lives in an identity database,
// while this row lives in cms_blazor with the transactions that move it, so that a deposit can
// change both balances and the transaction rows in ONE database transaction. Handlers check the
// owner exists before touching money. Every credit row belongs to a CONSUMER -- a CHECK constraint
// pins OwnerType -- and a back-office user's balance is their budget (BudgetEntity), in money.
//
// Reserved is the part of Balance already promised to transactions this owner pays for that are
// still Pending or Processing; what they can spend right now is Balance - Reserved. Both columns
// are only ever changed by conditional ExecuteUpdate statements, never by a tracked
// read-modify-write -- see PartyLedgerExtensions.
public class CreditEntity : BaseEntity
{
    public Guid OwnerId { get; set; }
    public PartyType OwnerType { get; set; }

    public decimal Balance { get; set; }

    public decimal Reserved { get; set; }

    public ICollection<CreditHistoryEntity> Histories { get; set; } = new List<CreditHistoryEntity>();
}
