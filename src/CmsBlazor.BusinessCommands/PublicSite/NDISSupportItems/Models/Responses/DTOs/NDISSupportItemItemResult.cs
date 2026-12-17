using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs;

public sealed class NDISSupportItemItemResult : BaseItemResult<NDISSupportItemItemResult>
{
    public string SupportItemNumber { get; set; } = string.Empty;
    public string SupportItemName { get; set; } = string.Empty;
    public Guid NDISRegistrationGroupId { get; set; }
    public Guid NDISSupportCategoryId { get; set; }
    public NDISSupportUnit Unit { get; set; }
    public bool RequiresQuote { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Type { get; set; } = string.Empty;
    public NDISSupportCatalogueStatus CatalogueStatus { get; set; }
    public List<NDISSupportItemPriceDto> Prices { get; set; } = [];
}
