using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.QueryExtensions;

public static class NDISRegistrationGroupQueryHandlerExtensions
{
    public static IQueryable<NDISRegistrationGroupEntity> BuildQueryWithSearchCriteria(
        this IQueryable<NDISRegistrationGroupEntity> queryable,
        SearchCriteriaNDISRegistrationGroupRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(g => g.RegistrationGroupName.ToLower().Contains(term));
        }

        return queryable;
    }
}
