using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// A master-list attribute a product can be given (ProductAttributeEntity) -- e.g. Duration. It means
// nothing on its own: each variant of a product that has it holds its own value
// (VariantAttributeValueEntity).
public class AttributeEntity : BaseEntity
{
    // Unique and never changes.
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
