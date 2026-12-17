namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;

// What a consumer can buy credits as: the Credit product's variants currently on sale per Point, the
// default first, each with its price in every currency it's sold in -- per one point (= one credit).
// Nothing converts between currencies: each price is set on its own.
public sealed class CreditOfferItemResult
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitTypeCode { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
    public List<CreditOfferVariantItemResult> Variants { get; set; } = [];
}

public sealed class CreditOfferVariantItemResult
{
    public Guid VariantId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }

    // One per currency it can be paid in, by currency code.
    public List<CreditOfferPriceItemResult> Prices { get; set; } = [];
    public List<CreditOfferAttributeItemResult> Attributes { get; set; } = [];
}

public sealed class CreditOfferPriceItemResult
{
    public string CurrencyCode { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = string.Empty;
    public int CurrencyDecimalPlaces { get; set; }

    // Per one point.
    public decimal UnitPrice { get; set; }
}

public sealed class CreditOfferAttributeItemResult
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
