using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class BudgetSearchQueryExtensions
{
    public static IQueryable<BudgetHistoryEntity> BuildQueryWithSearchCriteria(this IQueryable<BudgetHistoryEntity> queryable, SearchCriteriaBudgetHistoryRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Reason.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(criteria.CurrencyCode))
        {
            var currencyCode = criteria.CurrencyCode.Trim().ToUpperInvariant();
            queryable = queryable.Where(x => x.Budget.CurrencyCode == currencyCode);
        }

        return queryable;
    }

    public static IQueryable<TransactionEntity> BuildQueryWithSearchCriteria(this IQueryable<TransactionEntity> queryable, SearchCriteriaBudgetDepositRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.CurrencyCode.ToLower().Contains(term));
        }

        if (criteria.Status is { } status)
        {
            queryable = queryable.Where(x => x.Status == status);
        }

        return queryable;
    }
}
