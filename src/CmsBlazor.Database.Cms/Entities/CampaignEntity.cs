using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// A campaign: a set of rules (CampaignRuleEntity) that reward consumers for something they did, paid
// for by one back-office account -- its FUNDER -- out of their own budget, in CurrencyCode. When any
// one of its rules has all its conditions met, that rule's reward events each issue one reward
// redemption (RewardRedemptionEntity), which a Reward transaction then pays out.
//
// The funder is FK-less (the account is in cms_backoffice), qualified by FunderType (pinned to
// BackOfficeUser by a CHECK) with a name snapshot, like every party in this database.
//
// Status is the CURRENT state; every state it has been in is appended to CampaignStatusHistories,
// and that history -- not Status -- decides whether an event happened while the campaign was
// Active. Rules, currency, funder and start are locked once it leaves Draft.
public class CampaignEntity : BaseEntity
{
    // How code and admins refer to it -- stored upper-cased, unique, never changes.
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // The real currency the funder's budget pays redemptions in (the Credit product's price in it).
    public string CurrencyCode { get; set; } = string.Empty;

    public Guid FunderId { get; set; }
    public PartyType FunderType { get; set; }
    public string FunderFullName { get; set; } = string.Empty;

    // Only events at or after StartsAt, and before EndsAt (null = until it's ended), count.
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }

    // Null = no limit. IssuedRedemptions counts the Pending and Granted redemptions issued so far and
    // only ever changes by a conditional ExecuteUpdate -- the gate that stops two evaluations both
    // taking the last slot. A CHECK keeps it within the limit.
    public int? MaxRedemptions { get; set; }
    public int IssuedRedemptions { get; set; }

    public CampaignStatus Status { get; set; }

    public ICollection<CampaignRuleEntity> Rules { get; set; } = new List<CampaignRuleEntity>();
    public ICollection<CampaignStatusHistoryEntity> StatusHistories { get; set; } = new List<CampaignStatusHistoryEntity>();
}
