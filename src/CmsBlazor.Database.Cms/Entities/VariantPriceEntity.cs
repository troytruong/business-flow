using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// One price a variant has had IN ONE CURRENCY: an amount of that currency per one of its product
// type's unit (fixed once the type has products). A variant can be paid in several currencies, each
// with its own price and its own history -- set separately, since nothing converts between
// currencies -- and it is on sale in exactly the currencies it has a current price in.
//
// A price is NEVER edited in place: setting a new one closes the current row in that currency
// (EffectiveTo) and opens another, so the history reads on its own, and at most one row per variant
// per currency is current (a partial unique index). Purchases don't point here -- each transaction
// keeps its own snapshot of the price and currency it paid (TransactionEntity.UnitPrice/CurrencyCode).
public class VariantPriceEntity : BaseEntity
{
    public Guid VariantId { get; set; }
    public ProductVariantEntity Variant { get; set; }

    public Guid CurrencyId { get; set; }
    public CurrencyEntity Currency { get; set; }

    // Always positive (CHECK) -- deactivate instead of making free.
    public decimal Amount { get; set; }

    public DateTime EffectiveFrom { get; set; }

    // Null while this is the current price.
    public DateTime? EffectiveTo { get; set; }
}
