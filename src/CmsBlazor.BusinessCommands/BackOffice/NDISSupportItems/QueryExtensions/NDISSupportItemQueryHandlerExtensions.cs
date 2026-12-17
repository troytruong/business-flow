using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.QueryExtensions;

public static class NDISSupportItemQueryHandlerExtensions
{
    public static IQueryable<NDISSupportItemEntity> BuildQueryWithSearchCriteria(
        this IQueryable<NDISSupportItemEntity> queryable,
        SearchCriteriaNDISSupportItemRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(i => i.SupportItemName.ToLower().Contains(term) || i.SupportItemNumber.ToLower().Contains(term));
        }

        if (searchCriteria.NDISRegistrationGroupId.HasValue)
        {
            queryable = queryable.Where(i => i.NDISRegistrationGroupId == searchCriteria.NDISRegistrationGroupId.Value);
        }

        if (searchCriteria.NDISSupportCategoryId.HasValue)
        {
            queryable = queryable.Where(i => i.NDISSupportCategoryId == searchCriteria.NDISSupportCategoryId.Value);
        }

        return queryable;
    }
}
