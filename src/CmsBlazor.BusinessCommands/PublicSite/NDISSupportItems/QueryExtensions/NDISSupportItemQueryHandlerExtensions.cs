using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.QueryExtensions;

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

        return queryable;
    }

    public static IQueryable<NDISSupportItemEntity> QueryBySupportCategoryNumber(
        this IQueryable<NDISSupportItemEntity> queryable,
        int supportCategoryNumber)
    {
        return queryable.Where(i => i.NDISSupportCategory.SupportCategoryNumber == supportCategoryNumber);
    }
}
