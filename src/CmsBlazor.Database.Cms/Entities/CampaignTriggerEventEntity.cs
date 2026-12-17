using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// Something a consumer did that campaign rules can react to -- shared by every campaign, recorded
// once: unique on (TriggerType, SourceId), so recording the same registration twice is harmless.
// A registration is DISCOVERED (it happens in cms_consumer, which no transaction here can span).
//
// The consumer is FK-less (cms_consumer), with snapshots. Facts is the JSON snapshot of what the
// conditions read (see CampaignFacts), completed when the event is evaluated so it stays auditable.
// Status Pending -> Evaluated is the claim: it only ever changes by a conditional update.
public class CampaignTriggerEventEntity : BaseEntity
{
    public CampaignTriggerType TriggerType { get; set; }

    public CampaignTriggerSourceType SourceType { get; set; }
    public Guid SourceId { get; set; }

    public Guid ConsumerId { get; set; }

    // Normalised: trimmed, lower-cased.
    public string ConsumerEmail { get; set; } = string.Empty;
    public string ConsumerFullName { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public string Facts { get; set; }

    public CampaignTriggerEventStatus Status { get; set; }
    public DateTime? EvaluatedAt { get; set; }
}
