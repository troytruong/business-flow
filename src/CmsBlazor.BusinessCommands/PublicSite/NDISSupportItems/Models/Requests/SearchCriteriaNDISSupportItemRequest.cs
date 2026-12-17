using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Requests;

public sealed class SearchCriteriaNDISSupportItemRequest : BasePaginatedSearchCriteria<NDISSupportItemSortByField>
{
    protected override (NDISSupportItemSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (NDISSupportItemSortByField.SupportItemNumber, GetEntityPropertyInfo<NDISSupportItemEntity>(nameof(NDISSupportItemEntity.SupportItemNumber))),
            (NDISSupportItemSortByField.SupportItemName, GetEntityPropertyInfo<NDISSupportItemEntity>(nameof(NDISSupportItemEntity.SupportItemName))),
            (NDISSupportItemSortByField.StartDate, GetEntityPropertyInfo<NDISSupportItemEntity>(nameof(NDISSupportItemEntity.StartDate))),
            (NDISSupportItemSortByField.EndDate, GetEntityPropertyInfo<NDISSupportItemEntity>(nameof(NDISSupportItemEntity.EndDate)))
        ];
    }
}
