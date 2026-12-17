using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// A variant's value for one of its product's attributes. One per (variant, attribute). ProductId is
// carried so two composite foreign keys can hold: (VariantId, ProductId) -> ProductVariants and
// (ProductId, AttributeId) -> ProductAttributes -- together, a value can only exist for an attribute
// assigned to the variant's own product.
public class VariantAttributeValueEntity : BaseEntity
{
    public Guid VariantId { get; set; }
    public ProductVariantEntity Variant { get; set; }

    public Guid AttributeId { get; set; }
    public AttributeEntity Attribute { get; set; }

    public Guid ProductId { get; set; }

    // Plain text for now; typed values can come later without reshaping the table.
    public string Value { get; set; } = string.Empty;
}
