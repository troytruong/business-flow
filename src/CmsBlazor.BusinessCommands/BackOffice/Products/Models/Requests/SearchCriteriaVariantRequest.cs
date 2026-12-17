using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// A product's variants, by code unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaVariantRequest : BasePaginatedSearchCriteria<VariantSortByField>
{
    public SearchCriteriaVariantRequest()
    {
        SortByField = VariantSortByField.Code;
        SortDirection = SortDirection.Ascending;
    }

    public bool? IsActive { get; set; }

    protected override (VariantSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (VariantSortByField.Code, GetEntityPropertyInfo<ProductVariantEntity>(nameof(ProductVariantEntity.Code))),
            (VariantSortByField.Name, GetEntityPropertyInfo<ProductVariantEntity>(nameof(ProductVariantEntity.Name)))
        ];
    }
}
