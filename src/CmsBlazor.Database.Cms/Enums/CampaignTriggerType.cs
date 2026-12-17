using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// What a campaign rule reacts to -- something a consumer did, recorded as a CampaignTriggerEvent.
// Each member is implemented by one ICampaignTrigger (BusinessCommands, BackOffice/Campaigns/Triggers):
// how its events are found and the condition fields it offers. A member with no implementation
// registered can't be chosen for a rule.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignTriggerType
{
    // A consumer account was created -- every consumer is a PublicSite consumer, whether they
    // registered themselves or an admin created the account.
    ConsumerRegistered
}
