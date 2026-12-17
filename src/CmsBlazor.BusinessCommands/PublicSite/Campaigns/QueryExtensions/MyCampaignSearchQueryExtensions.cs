using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Requests;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.QueryExtensions;

// The search criteria of each paginated list in this feature, as IQueryable -> IQueryable: the base
// criteria (date ranges), SearchTerm and the list's own filters. Ordering and paging are the handler's.
public static class MyCampaignSearchQueryExtensions
{
    public static IQueryable<RewardRedemptionEntity> BuildQueryWithSearchCriteria(this IQueryable<RewardRedemptionEntity> queryable, SearchCriteriaMyRewardRedemptionRequest criteria)
    {
        queryable = queryable.BuildQueryWithBaseSearchCriteria(criteria);
        if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
        {
            var term = criteria.SearchTerm.Trim().ToLower();
            queryable = queryable.Where(x => x.Campaign.Name.ToLower().Contains(term)
                    || x.RewardEvent.Name.ToLower().Contains(term));
        }

        if (criteria.Status is { } status)
        {
            queryable = queryable.Where(x => x.Status == status);
        }

        return queryable;
    }
}
