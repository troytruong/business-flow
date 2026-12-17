using CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.QueryExtensions;

public static class NDISSupportItemPriceQueryHandlerExtensions
{
    public static IQueryable<NDISSupportItemPriceEntity> BuildQueryWithSearchCriteria(
        this IQueryable<NDISSupportItemPriceEntity> queryable,
        SearchCriteriaNDISSupportItemPriceRequest searchCriteria)
    {
        return queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);
    }

    public static IQueryable<NDISSupportItemPriceEntity> QueryBySupportItemNumber(
        this IQueryable<NDISSupportItemPriceEntity> queryable,
        string supportItemNumber)
    {
        return queryable.Where(p => p.NDISSupportItem.SupportItemNumber == supportItemNumber);
    }
}
