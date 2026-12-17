using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;

// One owner's payment methods, newest first unless asked otherwise. SearchTerm matches the display name.
public sealed class SearchCriteriaPaymentMethodRequest : BasePaginatedSearchCriteria<PaymentMethodSortByField>
{
    public SearchCriteriaPaymentMethodRequest()
    {
        SortByField = PaymentMethodSortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    public PaymentMethodStatus? Status { get; set; }

    public PaymentType? PaymentType { get; set; }

    protected override (PaymentMethodSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (PaymentMethodSortByField.DisplayName, GetEntityPropertyInfo<PaymentMethodEntity>(nameof(PaymentMethodEntity.DisplayName)))
        ];
    }
}
