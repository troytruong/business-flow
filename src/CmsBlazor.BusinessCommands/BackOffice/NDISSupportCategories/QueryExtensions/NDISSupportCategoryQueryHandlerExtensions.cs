using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.QueryExtensions;

public static class NDISSupportCategoryQueryHandlerExtensions
{
    public static IQueryable<NDISSupportCategoryEntity> BuildQueryWithSearchCriteria(
        this IQueryable<NDISSupportCategoryEntity> queryable,
        SearchCriteriaNDISSupportCategoryRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(c => c.SupportCategoryName.ToLower().Contains(term));
        }

        return queryable;
    }
}
