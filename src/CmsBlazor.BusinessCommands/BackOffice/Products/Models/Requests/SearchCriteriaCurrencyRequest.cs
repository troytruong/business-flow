using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// Currencies, by code unless asked otherwise. SearchTerm matches the code or name.
public sealed class SearchCriteriaCurrencyRequest : BasePaginatedSearchCriteria<CurrencySortByField>
{
    public SearchCriteriaCurrencyRequest()
    {
        SortByField = CurrencySortByField.Code;
        SortDirection = SortDirection.Ascending;
    }

    public bool? IsActive { get; set; }

    // True: only the internal CREDIT currency; false: only real ones.
    public bool? IsInternal { get; set; }

    protected override (CurrencySortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (CurrencySortByField.Code, GetEntityPropertyInfo<CurrencyEntity>(nameof(CurrencyEntity.Code))),
            (CurrencySortByField.Name, GetEntityPropertyInfo<CurrencyEntity>(nameof(CurrencyEntity.Name)))
        ];
    }
}
