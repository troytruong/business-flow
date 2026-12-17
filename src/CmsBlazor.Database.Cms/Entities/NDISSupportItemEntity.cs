using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// NDIS Support Catalogue — SUPPORT_ITEM. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
public class NDISSupportItemEntity : BaseEntity, ISoftDeletable, IChangedTrackable
{
    // Structured code, e.g. "01_002_0107_1_1".
    public string SupportItemNumber { get; set; } = string.Empty;

    public string SupportItemName { get; set; } = string.Empty;

    public Guid NDISRegistrationGroupId { get; set; }
    public NDISRegistrationGroupEntity NDISRegistrationGroup { get; set; }

    public Guid NDISSupportCategoryId { get; set; }
    public NDISSupportCategoryEntity NDISSupportCategory { get; set; }

    public NDISSupportUnit Unit { get; set; }

    // True when the item is quotable (no fixed price limit — see NDISSupportItemPrice).
    public bool RequiresQuote { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    // Free-text pricing classification from the catalogue, e.g. "Price Limited Supports",
    // "Quotable Supports". Left as a string (not an enum) since the NDIA adds new values
    // between catalogue releases; blank on ~28% of current rows in the source data.
    public string Type { get; set; } = string.Empty;

    public NDISSupportCatalogueStatus CatalogueStatus { get; set; } = NDISSupportCatalogueStatus.Current;

    // Provision-condition flags from the catalogue. Source values are Y / N / NA;
    // null represents NA (not applicable to this item).
    public bool? NonFaceToFaceProvision { get; set; }
    public bool? ProviderTravel { get; set; }
    public bool? ShortNoticeCancellations { get; set; }
    public bool? NdiaRequestedReports { get; set; }
    public bool? IrregularSilSupports { get; set; }

    public ICollection<NDISSupportItemPriceEntity> Prices { get; set; } = new List<NDISSupportItemPriceEntity>();

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    // IChangedTrackable
    public Guid? LastChangedTrackingId { get; set; }
}
