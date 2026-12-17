using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// One sellable version of a product, told apart from its siblings by its code (unique within the
// product) and, when the product has attributes, by its attribute values -- a product without
// attributes can still have several variants -- and the thing that has a price (VariantPriceEntity). Every product has at least one variant and EXACTLY ONE
// default (a partial unique index) -- the one bought when nothing else chooses, e.g. creating an
// estimation.
public class ProductVariantEntity : BaseEntity
{
    public Guid ProductId { get; set; }
    public ProductEntity Product { get; set; }

    // Unique within its product, and never changes -- see VariantCodes.
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }

    public ICollection<VariantAttributeValueEntity> AttributeValues { get; set; } = new List<VariantAttributeValueEntity>();
    public ICollection<VariantPriceEntity> Prices { get; set; } = new List<VariantPriceEntity>();
}
