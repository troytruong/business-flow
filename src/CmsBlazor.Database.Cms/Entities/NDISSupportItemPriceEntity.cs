using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// NDIS Support Catalogue — SUPPORT_ITEM_PRICE. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
// Normalizes the catalogue's 10 wide jurisdiction price columns into one row per
// (NDISSupportItem, Jurisdiction) pair.
public class NDISSupportItemPriceEntity : BaseEntity, ISoftDeletable
{
    public Guid NDISSupportItemId { get; set; }
    public NDISSupportItemEntity NDISSupportItem { get; set; }

    public NDISSupportJurisdiction Jurisdiction { get; set; }

    // Null when the parent NDISSupportItem.RequiresQuote is true (no fixed price limit).
    public decimal? PriceLimit { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
