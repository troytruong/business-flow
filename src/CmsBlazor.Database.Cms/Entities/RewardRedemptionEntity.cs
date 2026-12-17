using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One consumer earning one reward event once: issued when a rule fires, then paid out by exactly one
// Reward transaction (TransactionId, set exactly when Granted -- a CHECK). This is campaign
// bookkeeping, not a second money record: the transaction is the money record.
//
// Unique (RewardEventId, TriggerEventId): one redemption per reward event per triggering event.
// OncePerConsumerId/-Email are set only for a once-per-consumer reward event, each unique with
// RewardEventId -- Postgres allows any number of NULLs, so repeatable rewards aren't constrained.
// Status only ever changes by a conditional update (Pending -> Granted is the payout's claim).
public class RewardRedemptionEntity : BaseEntity
{
    public Guid CampaignId { get; set; }
    public CampaignEntity Campaign { get; set; }

    public Guid RuleId { get; set; }
    public CampaignRuleEntity Rule { get; set; }

    public Guid RewardEventId { get; set; }
    public CampaignRewardEventEntity RewardEvent { get; set; }

    public Guid TriggerEventId { get; set; }
    public CampaignTriggerEventEntity TriggerEvent { get; set; }

    // FK-less (cms_consumer), with snapshots.
    public Guid ConsumerId { get; set; }
    public string ConsumerEmail { get; set; } = string.Empty;
    public string ConsumerFullName { get; set; } = string.Empty;

    // The reward event's points when it was issued.
    public decimal Points { get; set; }

    public RewardRedemptionStatus Status { get; set; }
    public string DeclineReason { get; set; }

    public Guid? OncePerConsumerId { get; set; }
    public string OncePerConsumerEmail { get; set; }

    public DateTime IssuedAt { get; set; }

    public Guid? TransactionId { get; set; }
    public TransactionEntity Transaction { get; set; }
    public DateTime? GrantedAt { get; set; }
}
