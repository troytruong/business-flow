using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.PaymentMethods.Models.Requests;

// The caller's own payment methods, newest first unless asked otherwise. SearchTerm matches the display name.
public sealed class SearchCriteriaMyPaymentMethodRequest : BasePaginatedSearchCriteria<MyPaymentMethodSortByField>
{
    public SearchCriteriaMyPaymentMethodRequest()
    {
        SortByField = MyPaymentMethodSortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    public PaymentMethodStatus? Status { get; set; }

    public PaymentType? PaymentType { get; set; }

    protected override (MyPaymentMethodSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (MyPaymentMethodSortByField.DisplayName, GetEntityPropertyInfo<PaymentMethodEntity>(nameof(PaymentMethodEntity.DisplayName)))
        ];
    }
}
