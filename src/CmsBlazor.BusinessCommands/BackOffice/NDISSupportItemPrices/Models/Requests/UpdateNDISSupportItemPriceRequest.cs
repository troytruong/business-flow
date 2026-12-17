using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;

public sealed class UpdateNDISSupportItemPriceRequest
{
    [RequiredId("NDISSupportItemId is required.")]
    public Guid NDISSupportItemId { get; set; }
    public NDISSupportJurisdiction Jurisdiction { get; set; }
    [NotNegative("PriceLimit must not be negative.")]
    public decimal? PriceLimit { get; set; }
}
