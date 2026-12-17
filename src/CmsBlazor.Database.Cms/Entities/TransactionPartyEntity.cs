using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// The parties on a TransactionEntity -- kept in its own table (one row per transaction,
// enforced by a unique index on TransactionId) rather than as columns on the transaction itself, so
// "who was involved" can be queried and indexed from either side without widening the transaction
// row.
//
// A party is EITHER a consumer or a back-office admin, named by its *PartyType. Neither id carries a
// foreign key: this row lives in cms_blazor, the neutral middle ground between the two identity
// databases (an admin is in cms_backoffice, a consumer in cms_consumer), and this codebase never
// fakes a foreign key across databases. An id is therefore only meaningful qualified by its type --
// the same convention as TransactionEntity.ReferenceEntityId.
//
// *FullName are denormalized snapshots, following EstimationEntity.OwnerFullName: they keep the
// history readable without a cross-database lookup, and survive the party being renamed or deleted.
public class TransactionPartyEntity : BaseEntity
{
    public Guid TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; }

    // Where the value comes FROM -- the admin whose budget pays for a credit sale, or the consumer
    // spending credits on an estimation. All three are null when the value comes from OUTSIDE the
    // system: an owner's deposit into their own budget, or a consumer buying credits with their own
    // money -- nobody's balance here pays for either.
    public Guid? FromPartyId { get; set; }
    public PartyType? FromPartyType { get; set; }
    public string FromPartyFullName { get; set; }

    // Where the value goes TO. All three are null for a purchase: the credits a consumer spends on a
    // product are consumed, not paid to anyone. A deposit always has a recipient.
    public Guid? ToPartyId { get; set; }
    public PartyType? ToPartyType { get; set; }
    public string ToPartyFullName { get; set; }
}
