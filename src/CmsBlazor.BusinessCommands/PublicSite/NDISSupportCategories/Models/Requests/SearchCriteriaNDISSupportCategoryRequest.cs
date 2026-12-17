using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Requests;

public sealed class SearchCriteriaNDISSupportCategoryRequest : BasePaginatedSearchCriteria<NDISSupportCategorySortByField>
{
    protected override (NDISSupportCategorySortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (NDISSupportCategorySortByField.SupportCategoryNumber, GetEntityPropertyInfo<NDISSupportCategoryEntity>(nameof(NDISSupportCategoryEntity.SupportCategoryNumber))),
            (NDISSupportCategorySortByField.SupportCategoryName, GetEntityPropertyInfo<NDISSupportCategoryEntity>(nameof(NDISSupportCategoryEntity.SupportCategoryName)))
        ];
    }
}
