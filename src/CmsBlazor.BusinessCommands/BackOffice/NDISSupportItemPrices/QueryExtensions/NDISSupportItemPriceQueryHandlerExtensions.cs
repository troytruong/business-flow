using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.QueryExtensions;

public static class NDISSupportItemPriceQueryHandlerExtensions
{
    public static IQueryable<NDISSupportItemPriceEntity> BuildQueryWithSearchCriteria(
        this IQueryable<NDISSupportItemPriceEntity> queryable,
        SearchCriteriaNDISSupportItemPriceRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (searchCriteria.NDISSupportItemId.HasValue)
        {
            queryable = queryable.Where(p => p.NDISSupportItemId == searchCriteria.NDISSupportItemId.Value);
        }

        return queryable;
    }
}
