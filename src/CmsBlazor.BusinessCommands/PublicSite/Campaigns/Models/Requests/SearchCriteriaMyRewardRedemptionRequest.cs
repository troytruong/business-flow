using System.Reflection;
using CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Enums;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Requests;

// The caller's own rewards, newest first unless asked otherwise. SearchTerm matches the campaign or the
// reward.
public sealed class SearchCriteriaMyRewardRedemptionRequest : BasePaginatedSearchCriteria<MyRewardRedemptionSortByField>
{
    public SearchCriteriaMyRewardRedemptionRequest()
    {
        SortByField = MyRewardRedemptionSortByField.IssuedAt;
        SortDirection = SortDirection.Descending;
    }

    public RewardRedemptionStatus? Status { get; set; }

    protected override (MyRewardRedemptionSortByField SortField, PropertyInfo PropertyInfo)[] InitializeSortFieldMapping()
    {
        return
        [
            (MyRewardRedemptionSortByField.IssuedAt, GetEntityPropertyInfo<RewardRedemptionEntity>(nameof(RewardRedemptionEntity.IssuedAt))),
            (MyRewardRedemptionSortByField.Points, GetEntityPropertyInfo<RewardRedemptionEntity>(nameof(RewardRedemptionEntity.Points)))
        ];
    }
}
