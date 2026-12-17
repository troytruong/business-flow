using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;

public sealed class EstimationSupportItemPriceItemResult : BaseItemResult<EstimationSupportItemPriceItemResult>
{
    // Traceability link back to the source catalogue row; the descriptive values below are the
    // frozen snapshot, not read live from it.
    public Guid LiveNDISSupportItemPriceId { get; set; }

    // All snapshotted at selection time (see EstimationSupportItemPriceEntity) — these reflect the
    // catalogue as it was when the consumer selected, not the latest import.
    public Guid NDISSupportItemId { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public NDISSupportJurisdiction Jurisdiction { get; set; }
    public decimal? PriceLimit { get; set; }

    public decimal Quantity { get; set; }

    // PriceLimit * Quantity at selection time — null when PriceLimit was null (RequiresQuote items).
    public decimal? Subtotal { get; set; }
}
