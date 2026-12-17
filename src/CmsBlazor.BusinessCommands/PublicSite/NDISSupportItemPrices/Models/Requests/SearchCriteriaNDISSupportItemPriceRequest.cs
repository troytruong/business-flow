using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Requests;

public sealed class SearchCriteriaNDISSupportItemPriceRequest : BasePaginatedSearchCriteria<NDISSupportItemPriceSortByField>
{
    protected override (NDISSupportItemPriceSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (NDISSupportItemPriceSortByField.Jurisdiction, GetEntityPropertyInfo<NDISSupportItemPriceEntity>(nameof(NDISSupportItemPriceEntity.Jurisdiction))),
            (NDISSupportItemPriceSortByField.PriceLimit, GetEntityPropertyInfo<NDISSupportItemPriceEntity>(nameof(NDISSupportItemPriceEntity.PriceLimit)))
        ];
    }
}
