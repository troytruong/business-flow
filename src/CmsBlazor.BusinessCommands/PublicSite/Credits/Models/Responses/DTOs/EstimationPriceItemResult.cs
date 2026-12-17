namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Responses.DTOs;

// What creating one estimation costs right now: the Estimation product's default variant, per Each,
// in the internal currency (credits).
public sealed class EstimationPriceItemResult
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
