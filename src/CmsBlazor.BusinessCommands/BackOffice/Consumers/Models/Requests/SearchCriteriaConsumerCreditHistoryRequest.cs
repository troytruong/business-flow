using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;

// A consumer's credit ledger, newest first unless asked otherwise. SearchTerm matches the reason.
public sealed class SearchCriteriaConsumerCreditHistoryRequest : BasePaginatedSearchCriteria<ConsumerCreditHistorySortByField>
{
    public SearchCriteriaConsumerCreditHistoryRequest()
    {
        SortByField = ConsumerCreditHistorySortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    protected override (ConsumerCreditHistorySortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (ConsumerCreditHistorySortByField.Amount, GetEntityPropertyInfo<CreditHistoryEntity>(nameof(CreditHistoryEntity.Amount)))
        ];
    }
}
