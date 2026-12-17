using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// Append-only: one row per status a campaign entered, and when. The campaign engine matches an event
// only if the campaign's latest status at the event's OccurredAt was Active -- so an event during a
// pause never counts, however late it's evaluated, and nothing counts retroactively.
public class CampaignStatusHistoryEntity : BaseEntity
{
    public Guid CampaignId { get; set; }
    public CampaignEntity Campaign { get; set; }

    public CampaignStatus Status { get; set; }

    public DateTime ChangedAt { get; set; }
}
