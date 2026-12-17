using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One movement of value between two parties. The pair of parties lives on its own
// TransactionPartyEntity and the settlement on its own TransactionPaymentEntity, so this row
// stays "what moved, how much, and where it is in its lifecycle" only.
//
// Status here is the CURRENT state; every state it has ever been in is appended to
// TransactionHistoryEntity, which is what makes the lifecycle auditable (same "current row +
// append-only ledger" shape as CreditEntity/CreditHistoryEntity).
//
// A consumer buying something is also just a transaction -- there is no separate purchase record.
// It is Paid, from the consumer to no recipient (the credits are consumed), its reference names what
// was bought (an Estimation), and the snapshot columns below copy the product, variant, unit, price
// and currency as they were at that moment.
public class TransactionEntity : BaseEntity
{
    // How many of the referenced item this transaction covers. Decimal, not int, to match
    // EstimationSupportItemPriceEntity.Quantity -- an NDIS support item is quoted in hours.
    public decimal Quantity { get; set; }

    // Always positive -- TransactionType alone decides which way value moved, exactly like
    // CreditHistoryEntity.Amount.
    public decimal Amount { get; set; }

    public TransactionStatus Status { get; set; }

    public TransactionType TransactionType { get; set; }

    // The item being paid for -- e.g. an EstimationEntity id. Deliberately NOT a foreign key even
    // though Estimation now shares this database: the target is polymorphic, so it is a plain id
    // qualified by ReferenceEntityType, and a future target may not live here at all. Null when the
    // transaction settles nothing but itself.
    public Guid? ReferenceEntityId { get; set; }

    public TransactionReferenceType ReferenceEntityType { get; set; }

    // Snapshot of what was bought, taken when the transaction was created -- set for a purchase or a
    // credit sale, null for a plain top-up. Deliberately copies, not foreign keys: a transaction is a
    // financial record and must read exactly as it happened, whatever later happens to the catalogue.
    // The codes never change, so the product, type, variant and unit can still be found.
    public string ProductCode { get; set; }
    public string ProductName { get; set; }
    public string ProductTypeCode { get; set; }
    public string ProductTypeName { get; set; }
    public string VariantCode { get; set; }
    public string VariantName { get; set; }

    // The variant's attribute values at that moment: a JSON array of { code, name, value }.
    public string VariantAttributes { get; set; }

    public string UnitTypeCode { get; set; }
    public string UnitTypeName { get; set; }

    // The price of ONE unit at that moment, in CurrencyCode. Amount is the total: UnitPrice * Quantity.
    public decimal? UnitPrice { get; set; }

    // The currency Amount and UnitPrice are in. The internal currency (CREDIT) moves ledger balances
    // by Amount; a real one (AUD) was paid outside the system, and the ledgers move what was
    // delivered instead -- Quantity points, as credits. Every transaction has one: a top-up is CREDIT.
    public string CurrencyCode { get; set; }

    public TransactionPartyEntity TransactionParty { get; set; }
    public TransactionPaymentEntity TransactionPayment { get; set; }
    public ICollection<TransactionHistoryEntity> Histories { get; set; } = new List<TransactionHistoryEntity>();
}
