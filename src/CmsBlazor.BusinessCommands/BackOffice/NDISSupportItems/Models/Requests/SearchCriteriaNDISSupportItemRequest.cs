using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Requests;

public sealed class SearchCriteriaNDISSupportItemRequest : BasePaginatedSearchCriteria<NDISSupportItemSortByField>
{
    // Optional narrowing filters, in addition to SearchTerm (matched against SupportItemName).
    public Guid? NDISRegistrationGroupId { get; set; }
    public Guid? NDISSupportCategoryId { get; set; }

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
