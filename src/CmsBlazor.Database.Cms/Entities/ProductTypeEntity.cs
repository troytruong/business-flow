using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// What kind of thing a product is -- Estimation, Credit -- which decides the ONE unit it is sold in:
// every price of its products is an amount of some currency per one of that unit. The unit can't
// change once the type has products, or their prices would silently change meaning. The CURRENCY is
// not the type's: each variant is priced separately in every currency it can be paid in (see
// VariantPriceEntity).
public class ProductTypeEntity : BaseEntity
{
    // Unique and never changes -- see ProductTypeCodes.
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public Guid UnitTypeId { get; set; }
    public UnitTypeEntity UnitType { get; set; }

    public bool IsActive { get; set; }
}
