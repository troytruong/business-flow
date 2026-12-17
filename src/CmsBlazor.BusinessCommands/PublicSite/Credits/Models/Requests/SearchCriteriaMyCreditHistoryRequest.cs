using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Credits.Models.Requests;

// The caller's own credit ledger, newest first unless asked otherwise. SearchTerm matches the reason.
public sealed class SearchCriteriaMyCreditHistoryRequest : BasePaginatedSearchCriteria<MyCreditHistorySortByField>
{
    public SearchCriteriaMyCreditHistoryRequest()
    {
        SortByField = MyCreditHistorySortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    protected override (MyCreditHistorySortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (MyCreditHistorySortByField.Amount, GetEntityPropertyInfo<CreditHistoryEntity>(nameof(CreditHistoryEntity.Amount)))
        ];
    }
}
