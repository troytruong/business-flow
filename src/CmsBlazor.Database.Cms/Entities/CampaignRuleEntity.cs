using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One rule of a campaign: when a TriggerType event happens and ALL of its conditions hold, each of
// its reward events issues one redemption. A campaign's rules are tried in Priority order (unique
// within the campaign) and only the FIRST one that matches fires -- which is what makes tiers safe.
// A rule with no conditions matches every event of its trigger.
public class CampaignRuleEntity : BaseEntity
{
    public Guid CampaignId { get; set; }
    public CampaignEntity Campaign { get; set; }

    public string Name { get; set; } = string.Empty;

    public CampaignTriggerType TriggerType { get; set; }

    // Lower is tried first.
    public int Priority { get; set; }

    public ICollection<CampaignRuleConditionEntity> Conditions { get; set; } = new List<CampaignRuleConditionEntity>();
    public ICollection<CampaignRewardEventEntity> RewardEvents { get; set; } = new List<CampaignRewardEventEntity>();
}
