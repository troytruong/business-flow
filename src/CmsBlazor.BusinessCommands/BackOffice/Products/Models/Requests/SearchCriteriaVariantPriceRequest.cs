using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;

// A variant's price history, newest first unless asked otherwise. SearchTerm matches the currency code.
public sealed class SearchCriteriaVariantPriceRequest : BasePaginatedSearchCriteria<VariantPriceSortByField>
{
    public SearchCriteriaVariantPriceRequest()
    {
        SortByField = VariantPriceSortByField.EffectiveFrom;
        SortDirection = SortDirection.Descending;
    }

    // Only prices in this currency.
    public Guid? CurrencyId { get; set; }

    // True: only current prices; false: only closed ones.
    public bool? IsCurrent { get; set; }

    protected override (VariantPriceSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (VariantPriceSortByField.EffectiveFrom, GetEntityPropertyInfo<VariantPriceEntity>(nameof(VariantPriceEntity.EffectiveFrom))),
            (VariantPriceSortByField.Amount, GetEntityPropertyInfo<VariantPriceEntity>(nameof(VariantPriceEntity.Amount)))
        ];
    }
}
