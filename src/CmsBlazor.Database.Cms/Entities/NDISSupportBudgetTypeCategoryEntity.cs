using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// Many-to-many mapping between NDISSupportBudgetType and NDISSupportCategory -- master data,
// seeded via migration from support-budget.csv (see SeedNDISSupportBudgetTypes), not user-editable.
public class NDISSupportBudgetTypeCategoryEntity : BaseEntity, ISoftDeletable
{
    public NDISSupportBudgetType SupportBudgetCode { get; set; }
    public NDISSupportBudgetTypeEntity NDISSupportBudgetType { get; set; }

    // Deliberately NOT a foreign key to NDISSupportCategoryEntity.SupportCategoryNumber --
    // NDISSupportCategories starts empty on a fresh database (rows only exist once someone
    // actually imports the NDIS catalogue XLSX), but this master-data mapping must seed
    // successfully before any import ever runs. Matches how the source CSV itself expresses the
    // relationship: by category number, not by a foreign entity reference.
    public int SupportCategoryNumber { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
