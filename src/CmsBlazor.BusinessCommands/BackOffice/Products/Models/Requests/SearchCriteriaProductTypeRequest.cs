using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// Product types, by code unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaProductTypeRequest : BasePaginatedSearchCriteria<ProductTypeSortByField>
{
    public SearchCriteriaProductTypeRequest()
    {
        SortByField = ProductTypeSortByField.Code;
        SortDirection = SortDirection.Ascending;
    }

    public bool? IsActive { get; set; }

    // Only types sold in this unit.
    public Guid? UnitTypeId { get; set; }

    protected override (ProductTypeSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (ProductTypeSortByField.Code, GetEntityPropertyInfo<ProductTypeEntity>(nameof(ProductTypeEntity.Code))),
            (ProductTypeSortByField.Name, GetEntityPropertyInfo<ProductTypeEntity>(nameof(ProductTypeEntity.Name)))
        ];
    }
}
