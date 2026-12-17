using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;

public sealed class NDISSupportItemPriceItemResult : BaseItemResult<NDISSupportItemPriceItemResult>
{
    public Guid NDISSupportItemId { get; set; }
    public NDISSupportJurisdiction Jurisdiction { get; set; }
    public decimal? PriceLimit { get; set; }
}
