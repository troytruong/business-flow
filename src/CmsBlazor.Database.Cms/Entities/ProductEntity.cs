using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Database.Cms.Entities;

// Something that can be bought -- the Estimation product (a consumer pays it every time they create
// an estimation) and the Credit product (sold to consumers for money). Its product type decides the
// units it is sold in and the currency it is paid in; it is sold as one of its variants, each priced
// per unit. Attributes assigned to it are carried by all of its variants, each with its own value.
//
// Code is how code finds a product (ProductCodes), never Name, which admins may reword. Code and
// ProductTypeId never change once created.
public class ProductEntity : BaseEntity, ISoftDeletable
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public Guid ProductTypeId { get; set; }
    public ProductTypeEntity ProductType { get; set; }

    // An inactive product can't be bought.
    public bool IsActive { get; set; }

    public ICollection<ProductAttributeEntity> Attributes { get; set; } = new List<ProductAttributeEntity>();
    public ICollection<ProductVariantEntity> Variants { get; set; } = new List<ProductVariantEntity>();

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
