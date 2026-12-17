using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;

// One of the calling consumer's credit purchases, as the transaction snapshotted it. Points arrive
// in their credits only once Status is Completed.
public sealed class CreditPurchaseItemResult : BaseItemResult<CreditPurchaseItemResult>
{
    public string Status { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string VariantCode { get; set; } = string.Empty;
    public string VariantName { get; set; } = string.Empty;
    public Guid? PaymentMethodId { get; set; }
}
