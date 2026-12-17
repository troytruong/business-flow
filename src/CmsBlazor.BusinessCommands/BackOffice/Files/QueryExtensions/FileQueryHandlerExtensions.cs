using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.QueryExtensions;

public static class FileQueryHandlerExtensions
{
    public static IQueryable<FileEntity> BuildQueryWithSearchCriteria(
        this IQueryable<FileEntity> queryable,
        SearchCriteriaFileRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(f => f.FileName.ToLower().Contains(term));
        }

        return queryable;
    }
}
