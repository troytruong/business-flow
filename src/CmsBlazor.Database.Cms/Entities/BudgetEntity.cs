using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One currency of a back-office account's budget. Every back-office account owns a budget of MONEY,
// held in real currencies only (never the internal CREDIT currency), with a separate balance per
// currency: one row per (OwnerId, OwnerType, CurrencyCode), enforced by a unique index.
//
// A budget holds exactly the currencies its OWNER has added -- any active real currency -- and a row
// is what "the budget holds this currency" means. The owner can remove a currency again only while
// it is empty (nothing in it, nothing held, no deposit into it still open): the row is soft-deleted,
// never dropped, so its ledger survives, and adding the currency back restores that same row. A
// CHECK constraint keeps a removed row empty.
//
// A budget only ever GROWS through its owner's own deposit (money paid in from outside the system,
// with one of the owner's payment methods) -- nobody else can put money into it -- and shrinks when
// the owner's transactions settle: selling a consumer credits costs the sale's price, in the sale's
// currency. Nothing converts between currencies.
//
// Owned the same way as CreditEntity -- OwnerId qualified by OwnerType, no foreign key (the account
// is in cms_backoffice); a CHECK constraint pins OwnerType to BackOfficeUser. Every settled change is
// appended to BudgetHistoryEntity, so Balance can always be reconstructed from that ledger.
//
// Reserved is the part of Balance already promised to transactions this owner pays for that are
// still Pending or Processing; what they can spend right now is Balance - Reserved. Both columns
// are only ever changed by conditional ExecuteUpdate statements, never by a tracked
// read-modify-write -- see PartyLedgerExtensions.
public class BudgetEntity : BaseEntity, ISoftDeletable
{
    public Guid OwnerId { get; set; }
    public PartyType OwnerType { get; set; }

    // A real (non-internal) currency's code -- see CurrencyEntity.
    public string CurrencyCode { get; set; } = string.Empty;

    public decimal Balance { get; set; }

    public decimal Reserved { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public ICollection<BudgetHistoryEntity> Histories { get; set; } = new List<BudgetHistoryEntity>();
}
