using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Whether the campaign engine has looked at a trigger event yet. Pending -> Evaluated happens once,
// as a conditional update, which is what stops two evaluations of the same event.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignTriggerEventStatus
{
    Pending,
    Evaluated
}
