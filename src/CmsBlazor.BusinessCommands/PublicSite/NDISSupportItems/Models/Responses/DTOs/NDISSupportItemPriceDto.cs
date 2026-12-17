using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs;

public sealed class NDISSupportItemPriceDto
{
    public NDISSupportJurisdiction Jurisdiction { get; set; }
    public decimal? PriceLimit { get; set; }
}
