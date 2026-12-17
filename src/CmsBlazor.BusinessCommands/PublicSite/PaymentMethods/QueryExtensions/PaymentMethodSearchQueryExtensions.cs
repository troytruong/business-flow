using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class PaymentMethodSearchQueryExtensions
{
    public static IQueryable<PaymentMethodEntity> BuildQueryWithSearchCriteria(this IQueryable<PaymentMethodEntity> queryable, SearchCriteriaMyPaymentMethodRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.DisplayName.ToLower().Contains(term));
        }

        if (criteria.Status is { } status)
        {
            queryable = queryable.Where(x => x.Status == status);
        }

        if (criteria.PaymentType is { } paymentType)
        {
            queryable = queryable.Where(x => x.PaymentType == paymentType);
        }

        return queryable;
    }
}
