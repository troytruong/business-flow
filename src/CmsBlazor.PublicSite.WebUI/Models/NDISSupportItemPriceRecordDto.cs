namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Responses.DTOs.NDISSupportItemPriceItemResult
// -- the standalone, Id-bearing price record (distinct from the lightweight NDISSupportItemPriceDto
// embedded on NDISSupportItemDto.Prices, which has no Id). This Id is what StoreEstimationLineRequest
// needs as LiveNDISSupportItemPriceId -- there is no other way to select "this exact price row" for
// an estimate.
public sealed class NDISSupportItemPriceRecordDto
{
    public Guid Id { get; set; }
    public Guid NDISSupportItemId { get; set; }
    public string Jurisdiction { get; set; } = string.Empty;
    public decimal? PriceLimit { get; set; }
}
