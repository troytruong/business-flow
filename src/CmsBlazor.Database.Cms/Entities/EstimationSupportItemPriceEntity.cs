using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One line of an Estimation — a specific NDISSupportItemPrice (jurisdiction-priced NDIS support
// item) with a quantity. Every price-descriptive value is a point-in-time SNAPSHOT taken at
// selection time (NDISSupportItemId/SupportItemNumber/Jurisdiction/PriceLimit/Subtotal), NOT read
// live from the LiveNDISSupportItemPrice navigation — a price catalogue re-import after the selection
// was made must not silently change what a consumer already recorded. LiveNDISSupportItemPriceId is
// kept as the traceability link back to the source catalogue row, but the response is built from
// the snapshot columns, not from that navigation.
public class EstimationSupportItemPriceEntity : BaseEntity, ISoftDeletable
{
    public Guid EstimationId { get; set; }
    public EstimationEntity Estimation { get; set; }

    // Link back to the source catalogue price row this line was derived from (audit/traceability).
    // Named "Live" to make explicit that it reflects the CURRENT catalogue, which may have drifted
    // from this line's snapshot columns below — those columns, not this navigation, build the
    // response, so it is never loaded to do so.
    public Guid LiveNDISSupportItemPriceId { get; set; }
    public NDISSupportItemPriceEntity LiveNDISSupportItemPrice { get; set; }

    // --- Snapshot of the selected price/item, frozen at selection time ---
    public Guid NDISSupportItemId { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public NDISSupportJurisdiction Jurisdiction { get; set; }
    public decimal? PriceLimit { get; set; }

    public decimal Quantity { get; set; }

    // Snapshot of PriceLimit * Quantity at the time this selection was stored; null when the
    // selected price has no fixed PriceLimit (RequiresQuote items).
    public decimal? Subtotal { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
