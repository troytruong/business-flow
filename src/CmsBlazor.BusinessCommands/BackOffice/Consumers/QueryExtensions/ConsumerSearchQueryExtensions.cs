using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class ConsumerSearchQueryExtensions
{
    public static IQueryable<CreditHistoryEntity> BuildQueryWithSearchCriteria(this IQueryable<CreditHistoryEntity> queryable, SearchCriteriaConsumerCreditHistoryRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Reason.ToLower().Contains(term));
        }

        return queryable;
    }

    // One consent type's history table: the base criteria and Status. ConsentType picks the tables
    // and SearchTerm matches the merged rows -- see GetConsumerConsentHistoryQueryHandler.
    public static IQueryable<TEntity> BuildQueryWithSearchCriteria<TEntity>(this IQueryable<TEntity> queryable, SearchCriteriaConsumerConsentHistoryRequest criteria)
        where TEntity : ConsumerConsentHistoryEntityBase
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (criteria.Status is { } status)
        {
            queryable = queryable.Where(x => x.Status == status);
        }

        return queryable;
    }
}
