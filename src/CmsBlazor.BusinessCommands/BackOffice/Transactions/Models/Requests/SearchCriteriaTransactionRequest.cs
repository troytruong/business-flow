using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;

// Transactions, newest first unless asked otherwise. SearchTerm matches the currency, the product or a
// party's name.
public sealed class SearchCriteriaTransactionRequest : BasePaginatedSearchCriteria<TransactionSortByField>
{
    public SearchCriteriaTransactionRequest()
    {
        SortByField = TransactionSortByField.CreatedDate;
        SortDirection = SortDirection.Descending;
    }

    // Either side -- paying or receiving.
    public Guid? PartyId { get; set; }

    public TransactionType? TransactionType { get; set; }

    public TransactionStatus? Status { get; set; }

    protected override (TransactionSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (TransactionSortByField.Amount, GetEntityPropertyInfo<TransactionEntity>(nameof(TransactionEntity.Amount)))
        ];
    }
}
