using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;

public sealed class CreateNDISSupportItemPriceRequest
{
    [RequiredId("NDISSupportItemId is required.")]
    public Guid NDISSupportItemId { get; set; }
    public NDISSupportJurisdiction Jurisdiction { get; set; }

    // Null when the parent NDISSupportItem.RequiresQuote is true (no fixed price limit).
    [NotNegative("PriceLimit must not be negative.")]
    public decimal? PriceLimit { get; set; }
}
