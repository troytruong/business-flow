using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.QueryExtensions;

public static class UserQueryHandlerExtensions
{
    public static IQueryable<BackOfficeIdentityEntity> BuildQueryWithSearchCriteria(
        this IQueryable<BackOfficeIdentityEntity> queryable,
        SearchCriteriaUserRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (!string.IsNullOrEmpty(searchCriteria.SearchTerm))
        {
            var term = searchCriteria.SearchTerm.ToLower();
            queryable = queryable.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                (u.UserName != null && u.UserName.ToLower().Contains(term)));
        }

        return queryable;
    }

    public static IQueryable<BackOfficeIdentityEntity> QueryByName(this IQueryable<BackOfficeIdentityEntity> query, string name)
    {
        return query.Where(p => p.FullName.Contains(name));
    }

    public static IQueryable<BackOfficeIdentityEntity> QueryByStatus(this IQueryable<BackOfficeIdentityEntity> query, bool isActive)
    {
        return query.Where(p => p.LockoutEnabled == !isActive);
    }
}
