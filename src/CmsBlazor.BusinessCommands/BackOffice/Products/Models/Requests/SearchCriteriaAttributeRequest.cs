using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// Attributes, by code unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaAttributeRequest : BasePaginatedSearchCriteria<AttributeSortByField>
{
    public SearchCriteriaAttributeRequest()
    {
        SortByField = AttributeSortByField.Code;
        SortDirection = SortDirection.Ascending;
    }

    public bool? IsActive { get; set; }

    protected override (AttributeSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (AttributeSortByField.Code, GetEntityPropertyInfo<AttributeEntity>(nameof(AttributeEntity.Code))),
            (AttributeSortByField.Name, GetEntityPropertyInfo<AttributeEntity>(nameof(AttributeEntity.Name)))
        ];
    }
}
