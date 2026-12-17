using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations;

// Which status each action moves a campaign from -- one, or for End either of two -- and to. The
// status validator checks the campaign is in a `from`; the handler's conditional update checks it
// again, so a concurrent move loses cleanly.
public static class CampaignStatusTransitions
{
    public static (CampaignStatus From, CampaignStatus? OrFrom, CampaignStatus To) Of(CampaignStatusAction action) => action switch
    {
        CampaignStatusAction.Activate => (CampaignStatus.Draft, null, CampaignStatus.Active),
        CampaignStatusAction.Pause => (CampaignStatus.Active, null, CampaignStatus.Paused),
        CampaignStatusAction.Resume => (CampaignStatus.Paused, null, CampaignStatus.Active),
        _ => (CampaignStatus.Active, CampaignStatus.Paused, CampaignStatus.Ended)
    };

    public static string Verb(CampaignStatusAction action) => action switch
    {
        CampaignStatusAction.Activate => "activated",
        CampaignStatusAction.Pause => "paused",
        CampaignStatusAction.Resume => "resumed",
        _ => "ended"
    };
}
