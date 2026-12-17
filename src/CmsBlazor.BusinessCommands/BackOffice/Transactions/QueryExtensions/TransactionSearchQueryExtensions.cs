using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class TransactionSearchQueryExtensions
{
    public static IQueryable<TransactionEntity> BuildQueryWithSearchCriteria(this IQueryable<TransactionEntity> queryable, SearchCriteriaTransactionRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.CurrencyCode.ToLower().Contains(term)
                    || x.ProductName.ToLower().Contains(term)
                    || x.TransactionParty.FromPartyFullName.ToLower().Contains(term)
                    || x.TransactionParty.ToPartyFullName.ToLower().Contains(term));
        }

        if (criteria.PartyId is { } partyId)
        {
            queryable = queryable.Where(x => x.TransactionParty.FromPartyId == partyId
                    || x.TransactionParty.ToPartyId == partyId);
        }

        if (criteria.TransactionType is { } transactionType)
        {
            queryable = queryable.Where(x => x.TransactionType == transactionType);
        }

        if (criteria.Status is { } status)
        {
            queryable = queryable.Where(x => x.Status == status);
        }

        return queryable;
    }

    public static IQueryable<PaymentMethodEntity> BuildQueryWithSearchCriteria(this IQueryable<PaymentMethodEntity> queryable, SearchCriteriaPaymentMethodRequest criteria)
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
