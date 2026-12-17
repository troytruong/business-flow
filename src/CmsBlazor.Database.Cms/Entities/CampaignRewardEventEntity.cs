using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One "effective event" of a rule: what a consumer gets when the rule fires. Each issues exactly ONE
// reward redemption per triggering event (a unique index on the redemption), and -- when
// OncePerConsumer -- at most one per consumer AND per email address ever, so re-registering earns
// nothing.
public class CampaignRewardEventEntity : BaseEntity
{
    public Guid RuleId { get; set; }
    public CampaignRuleEntity Rule { get; set; }

    public string Name { get; set; } = string.Empty;

    public RewardType RewardType { get; set; }

    // Whole credits (CHECK).
    public decimal Points { get; set; }

    public bool OncePerConsumer { get; set; }
}
