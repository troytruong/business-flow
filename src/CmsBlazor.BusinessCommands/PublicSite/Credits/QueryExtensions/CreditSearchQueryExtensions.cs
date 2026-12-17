using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class CreditSearchQueryExtensions
{
    public static IQueryable<TransactionEntity> BuildQueryWithSearchCriteria(this IQueryable<TransactionEntity> queryable, SearchCriteriaCreditPurchaseRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.VariantName.ToLower().Contains(term) || x.CurrencyCode.ToLower().Contains(term));
        }

        if (criteria.Status is { } status)
        {
            queryable = queryable.Where(x => x.Status == status);
        }

        return queryable;
    }

    public static IQueryable<CreditHistoryEntity> BuildQueryWithSearchCriteria(this IQueryable<CreditHistoryEntity> queryable, SearchCriteriaMyCreditHistoryRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Reason.ToLower().Contains(term));
        }

        return queryable;
    }
}
