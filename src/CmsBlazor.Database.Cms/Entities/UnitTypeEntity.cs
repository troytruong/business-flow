using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// Master data: a unit things are sold in -- Each for an estimation, Point for credits. Product types
// pick ONE (ProductTypeEntity.UnitTypeId); a unit belongs to no type and can serve several.
public class UnitTypeEntity : BaseEntity
{
    // Unique and never changes -- see UnitTypeCodes.
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
