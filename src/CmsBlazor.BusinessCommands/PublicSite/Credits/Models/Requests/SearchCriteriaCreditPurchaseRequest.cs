using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;

// The caller's own credit purchases, newest first unless asked otherwise. SearchTerm matches the variant
// or the currency.
public sealed class SearchCriteriaCreditPurchaseRequest : BasePaginatedSearchCriteria<CreditPurchaseSortByField>
{
    public SearchCriteriaCreditPurchaseRequest()
    {
        SortByField = CreditPurchaseSortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    public TransactionStatus? Status { get; set; }

    protected override (CreditPurchaseSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (CreditPurchaseSortByField.Amount, GetEntityPropertyInfo<TransactionEntity>(nameof(TransactionEntity.Amount)))
        ];
    }
}
