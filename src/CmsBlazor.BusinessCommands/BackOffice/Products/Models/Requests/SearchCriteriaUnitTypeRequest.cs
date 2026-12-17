using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// Unit types, by code unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaUnitTypeRequest : BasePaginatedSearchCriteria<UnitTypeSortByField>
{
    public SearchCriteriaUnitTypeRequest()
    {
        SortByField = UnitTypeSortByField.Code;
        SortDirection = SortDirection.Ascending;
    }

    public bool? IsActive { get; set; }

    protected override (UnitTypeSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (UnitTypeSortByField.Code, GetEntityPropertyInfo<UnitTypeEntity>(nameof(UnitTypeEntity.Code))),
            (UnitTypeSortByField.Name, GetEntityPropertyInfo<UnitTypeEntity>(nameof(UnitTypeEntity.Name)))
        ];
    }
}
