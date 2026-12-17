using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Where a campaign is in its lifecycle. Every change is appended to CampaignStatusHistories, which
// is what decides whether an event "happened while the campaign was Active":
//   Draft --activate--> Active --pause--> Paused --resume--> Active
//   Active/Paused --end--> Ended (terminal). Only a Draft can be edited freely or deleted.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignStatus
{
    Draft,
    Active,
    Paused,
    Ended
}
