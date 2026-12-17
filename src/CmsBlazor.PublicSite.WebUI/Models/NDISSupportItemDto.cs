namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs.NDISSupportItemItemResult.
public sealed class NDISSupportItemDto
{
    public Guid Id { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public string SupportItemName { get; set; } = string.Empty;
    public Guid NDISRegistrationGroupId { get; set; }
    public Guid NDISSupportCategoryId { get; set; }

    // "E"/"H"/"D"/"WK"/"MON"/"YR" — see CmsBlazor.Database.Cms.Enums.NDISSupportUnit.
    public string Unit { get; set; } = string.Empty;
    public bool RequiresQuote { get; set; }
    public string Type { get; set; } = string.Empty;
    public string CatalogueStatus { get; set; } = string.Empty;
    public List<NDISSupportItemPriceDto> Prices { get; set; } = [];
}

// Mirrors CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs.NDISSupportItemPriceDto
// (the lightweight version embedded on NDISSupportItemItemResult.Prices, not the standalone
// NDISSupportItemPriceItemResult returned by GetNDISSupportItemPricesBySupportItemNumber).
public sealed class NDISSupportItemPriceDto
{
    public string Jurisdiction { get; set; } = string.Empty;
    public decimal? PriceLimit { get; set; }
}
