using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// NDIS Support Catalogue — SUPPORT_CATEGORY. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
public class NDISSupportCategoryEntity : BaseEntity, ISoftDeletable
{
    // Numbered 1-21 in the current catalogue.
    public int SupportCategoryNumber { get; set; }

    public string SupportCategoryName { get; set; } = string.Empty;

    // Alternate label used in the NDIA's newer PACE portal for the same category number.
    public string SupportCategoryNamePace { get; set; } = string.Empty;

    // Which of the 4 NDIS plan budget types this category rolls up into -- set by
    // NDISSupportCatalogueImportProcessor on every catalogue import (looked up from the
    // NDISSupportBudgetTypeCategoryEntity master-data mapping, not read from the XLSX itself).
    // Nullable: an unmapped/future category number must not fail an import.
    public NDISSupportBudgetType? SupportBudgetCode { get; set; }
    public NDISSupportBudgetTypeEntity NDISSupportBudgetType { get; set; }

    public ICollection<NDISSupportItemEntity> NDISSupportItems { get; set; } = new List<NDISSupportItemEntity>();

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
