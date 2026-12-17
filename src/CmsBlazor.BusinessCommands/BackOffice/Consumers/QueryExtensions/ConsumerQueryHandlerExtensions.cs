using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryExtensions;

public static class ConsumerQueryHandlerExtensions
{
    public static IQueryable<ConsumerIdentityEntity> BuildQueryWithSearchCriteria(
        this IQueryable<ConsumerIdentityEntity> queryable,
        SearchCriteriaConsumerRequest searchCriteria)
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

    public static IQueryable<ConsumerIdentityEntity> QueryByName(this IQueryable<ConsumerIdentityEntity> query, string name)
    {
        return query.Where(p => p.FullName.Contains(name));
    }

    public static IQueryable<ConsumerIdentityEntity> QueryByStatus(this IQueryable<ConsumerIdentityEntity> query, bool isActive)
    {
        return query.Where(p => p.LockoutEnabled == !isActive);
    }
}
