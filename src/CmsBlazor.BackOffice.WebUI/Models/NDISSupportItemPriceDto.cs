namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors NDISSupportItemPriceItemResult.
public sealed class NDISSupportItemPriceDto
{
    public Guid Id { get; set; }
    public Guid NDISSupportItemId { get; set; }
    public string Jurisdiction { get; set; } = string.Empty;
    public decimal? PriceLimit { get; set; }
}
