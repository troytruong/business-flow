using System.Reflection;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;

public sealed class SearchCriteriaNDISSupportItemPriceRequest : BasePaginatedSearchCriteria<NDISSupportItemPriceSortByField>
{
    // Optional narrowing filter — SearchTerm isn't meaningful for this entity (no free-text field).
    public Guid? NDISSupportItemId { get; set; }

    protected override (NDISSupportItemPriceSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (NDISSupportItemPriceSortByField.Jurisdiction, GetEntityPropertyInfo<NDISSupportItemPriceEntity>(nameof(NDISSupportItemPriceEntity.Jurisdiction))),
            (NDISSupportItemPriceSortByField.PriceLimit, GetEntityPropertyInfo<NDISSupportItemPriceEntity>(nameof(NDISSupportItemPriceEntity.PriceLimit)))
        ];
    }
}
