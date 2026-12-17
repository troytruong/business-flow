using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// The 4 NDIS plan budget categories -- master data, seeded via migration from support-budget.csv
// (see SeedNDISSupportBudgetTypes), not user-editable. NDISSupportCategoryEntity.SupportBudgetCode
// and NDISSupportBudgetTypeCategoryEntity both reference this by Code, the natural key, not Id.
public class NDISSupportBudgetTypeEntity : BaseEntity, ISoftDeletable
{
    public NDISSupportBudgetType Code { get; set; }

    // Display label, e.g. "Capacity Building" -- distinct from Code's no-space enum form.
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public ICollection<NDISSupportBudgetTypeCategoryEntity> Categories { get; set; } = new List<NDISSupportBudgetTypeCategoryEntity>();

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
