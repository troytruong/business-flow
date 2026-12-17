using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.QueryExtensions;

public static class EstimationQueryHandlerExtensions
{
    public static IQueryable<EstimationEntity> BuildQueryWithSearchCriteria(
        this IQueryable<EstimationEntity> queryable,
        SearchCriteriaEstimationRequest searchCriteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(searchCriteria);

        if (searchCriteria.IsFavourite.HasValue)
        {
            queryable = queryable.Where(e => e.IsFavourite == searchCriteria.IsFavourite.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchCriteria.AliasName))
        {
            queryable = queryable.Where(e => e.AliasName != null && e.AliasName.Contains(searchCriteria.AliasName));
        }

        if (searchCriteria.Jurisdiction.HasValue)
        {
            queryable = queryable.Where(e => e.EstimationSupportItemPrices.Any(l => l.Jurisdiction == searchCriteria.Jurisdiction.Value));
        }

        if (!string.IsNullOrWhiteSpace(searchCriteria.InvitedEmail))
        {
            queryable = queryable.Where(e => e.SharedConsumers.Any(a => a.ConsumerEmail.Contains(searchCriteria.InvitedEmail)));
        }

        return queryable;
    }
}
