using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.QueryExtensions;
public static class PageQueryHandlerExtensions
{
    public static IQueryable<PageEntity> BuildQueryWithSearchCriteria(this IQueryable<PageEntity> queryable, SearchCriteriaPageRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);
        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var searchTerm = searchCriteria.SearchTerm.ToLower();

            queryable = queryable.Where(p =>
                p.Title.ToLower().Contains(searchTerm) ||
                p.Slug.ToLower().Contains(searchTerm) ||
                p.Content.ToLower().Contains(searchTerm)
            );
        }

        if (searchCriteria.PageStatus.HasValue)
        {
            queryable = queryable.Where(p => p.Status == searchCriteria.PageStatus.Value);
        }

        return queryable; // Return the modified queryable with search criteria applied
    }

    public static IQueryable<PageEntity> QueryBySlug(this IQueryable<PageEntity> query, string slug)
    {
        return query.Where(p => p.Slug == slug);
    }

    public static IQueryable<PageEntity> QueryByStatus(this IQueryable<PageEntity> query, string status)
    {
        return query.Where(p => p.Status.ToString() == status);
    }
}
