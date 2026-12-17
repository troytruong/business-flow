using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// How far discovery has read for one discovered trigger type (one row per type, unique). Each run
// re-reads a few minutes before DiscoveredUntil, so an account committed just after a read is never
// missed; the trigger events' unique index makes re-reading harmless.
public class CampaignTriggerCursorEntity : BaseEntity
{
    public CampaignTriggerType TriggerType { get; set; }
    public DateTime DiscoveredUntil { get; set; }
}
