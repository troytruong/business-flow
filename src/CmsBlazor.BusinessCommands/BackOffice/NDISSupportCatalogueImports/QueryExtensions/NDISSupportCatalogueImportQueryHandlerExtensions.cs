using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.QueryExtensions;

public static class NDISSupportCatalogueImportQueryHandlerExtensions
{
    public static IQueryable<NDISSupportCatalogueImportEntity> BuildQueryWithSearchCriteria(
        this IQueryable<NDISSupportCatalogueImportEntity> queryable,
        SearchCriteriaNDISSupportCatalogueImportRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(i => i.FileName.ToLower().Contains(term));
        }

        return queryable;
    }
}
