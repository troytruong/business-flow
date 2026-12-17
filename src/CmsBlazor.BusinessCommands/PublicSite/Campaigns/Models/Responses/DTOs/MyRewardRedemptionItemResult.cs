using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Campaigns.Models.Responses.DTOs;

// A reward the caller earned: Pending while it's on its way, Granted once the credits landed.
public sealed class MyRewardRedemptionItemResult : BaseItemResult<MyRewardRedemptionItemResult>
{
    public string CampaignName { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public RewardRedemptionStatus Status { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? GrantedAt { get; set; }
}
