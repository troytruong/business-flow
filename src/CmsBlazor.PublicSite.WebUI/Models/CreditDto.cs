namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs.EstimationPriceItemResult:
// what creating one estimation costs right now -- always in credits (the internal currency), per
// one estimation (unit "Each").
public sealed class EstimationPriceDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid VariantId { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string UnitTypeCode { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
}

// Mirrors CreditOfferItemResult -- the ways credits can be bought right now, each priced per point
// (one point = one credit) in every real currency it's sold in; the consumer picks the currency.
public sealed class CreditOfferDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnitTypeName { get; set; } = string.Empty;
    public List<CreditOfferVariantDto> Variants { get; set; } = [];
}

public sealed class CreditOfferVariantDto
{
    public Guid VariantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    // One per currency, by code.
    public List<CreditOfferPriceDto> Prices { get; set; } = [];
    public List<CreditOfferAttributeDto> Attributes { get; set; } = [];
}

public sealed class CreditOfferPriceDto
{
    public string CurrencyCode { get; set; } = string.Empty;
    // Per one credit.
    public decimal UnitPrice { get; set; }
}

public sealed class CreditOfferAttributeDto
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

// Mirrors CreditPurchaseItemResult -- one of the consumer's credit purchases. The points arrive in
// their credits only once Status is "Completed".
public sealed class CreditPurchaseDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
}

// Mirrors MyPaymentMethodItemResult -- one of the consumer's own payment methods.
public sealed class MyPaymentMethodDto
{
    public Guid Id { get; set; }
    // "CreditCard", "Cash" or "BankTransfer".
    public string PaymentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

// Mirrors MyCreditItemResult -- the signed-in consumer's own credits.
public sealed class MyCreditDto
{
    public decimal Balance { get; set; }
    public decimal Reserved { get; set; }
    // What they can spend on an estimation right now.
    public decimal Available { get; set; }
}

// Mirrors MyCreditHistoryItemResult -- one row of the consumer's credit ledger.
public sealed class MyCreditHistoryDto
{
    public Guid? TransactionId { get; set; }
    // "Incoming" (credits deposited) or "Outgoing" (spent on an estimation).
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}

// Mirrors MyRewardRedemptionItemResult -- a campaign reward the consumer earned: Pending while it's on
// its way, Granted once the credits landed.
public sealed class MyRewardDto
{
    public Guid Id { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public decimal Points { get; set; }
    // Pending or Granted.
    public string Status { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime? GrantedAt { get; set; }
}
