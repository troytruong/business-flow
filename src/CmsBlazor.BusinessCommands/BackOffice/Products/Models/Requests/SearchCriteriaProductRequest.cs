using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// Products, by code unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaProductRequest : BasePaginatedSearchCriteria<ProductSortByField>
{
    public SearchCriteriaProductRequest()
    {
        SortByField = ProductSortByField.Code;
        SortDirection = SortDirection.Ascending;
    }

    public bool? IsActive { get; set; }

    // Only products of this type.
    public Guid? ProductTypeId { get; set; }

    protected override (ProductSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (ProductSortByField.Code, GetEntityPropertyInfo<ProductEntity>(nameof(ProductEntity.Code))),
            (ProductSortByField.Name, GetEntityPropertyInfo<ProductEntity>(nameof(ProductEntity.Name)))
        ];
    }
}
