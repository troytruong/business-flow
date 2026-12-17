using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// A currency products are paid in -- each variant is priced separately in every currency it can be
// paid in (VariantPriceEntity). Real ones (AUD, USD) are money: paid outside the system with
// a payment method, or out of a back-office account's budget (which holds money in real currencies
// only). The one INTERNAL currency (CREDIT) is what consumers' Credits hold, so paying in it moves
// credits. A partial unique index allows exactly one
// internal currency, and IsInternal never changes after creation.
//
// There are no exchange rates: nothing converts between currencies -- a price in one currency says
// nothing about the price in another.
public class CurrencyEntity : BaseEntity
{
    // ISO 4217 for real currencies, or CREDIT. Unique and never changes -- see CurrencyCodes.
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; }
    public bool IsInternal { get; set; }
    public bool IsActive { get; set; }
}
