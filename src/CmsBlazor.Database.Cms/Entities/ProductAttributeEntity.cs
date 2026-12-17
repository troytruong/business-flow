using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// An attribute assigned to a product: every variant of the product carries it, with its own value.
// (ProductId, AttributeId) is unique, and is the key VariantAttributeValueEntity points at -- so a
// variant can only hold values for attributes assigned to its own product, and an attribute can't
// be removed from a product while any variant still has a value for it.
public class ProductAttributeEntity : BaseEntity
{
    public Guid ProductId { get; set; }
    public ProductEntity Product { get; set; }

    public Guid AttributeId { get; set; }
    public AttributeEntity Attribute { get; set; }
}
