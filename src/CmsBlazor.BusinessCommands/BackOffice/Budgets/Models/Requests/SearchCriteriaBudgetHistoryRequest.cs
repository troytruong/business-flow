using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;

// A budget's ledger, newest first unless asked otherwise. SearchTerm matches the reason.
public sealed class SearchCriteriaBudgetHistoryRequest : BasePaginatedSearchCriteria<BudgetHistorySortByField>
{
    public SearchCriteriaBudgetHistoryRequest()
    {
        SortByField = BudgetHistorySortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    // Only this currency of the budget (blank: every currency, removed ones too).
    public string CurrencyCode { get; set; }

    protected override (BudgetHistorySortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (BudgetHistorySortByField.Amount, GetEntityPropertyInfo<BudgetHistoryEntity>(nameof(BudgetHistoryEntity.Amount)))
        ];
    }
}
