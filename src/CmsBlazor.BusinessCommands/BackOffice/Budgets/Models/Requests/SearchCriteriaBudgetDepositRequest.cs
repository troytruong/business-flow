using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;

// The caller's own budget deposits, newest first unless asked otherwise. SearchTerm matches the currency code.
public sealed class SearchCriteriaBudgetDepositRequest : BasePaginatedSearchCriteria<TransactionSortByField>
{
    public SearchCriteriaBudgetDepositRequest()
    {
        SortByField = TransactionSortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    public TransactionStatus? Status { get; set; }

    protected override (TransactionSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (TransactionSortByField.Amount, GetEntityPropertyInfo<TransactionEntity>(nameof(TransactionEntity.Amount)))
        ];
    }
}
