using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// What a campaign rule condition looks at -- one of the facts recorded with a trigger event. Which
// fields a trigger offers is that trigger's definition (ICampaignTrigger); the operators and values
// each field accepts are CampaignConditionCatalogue.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignConditionField
{
    // The consumer's role (one of ConsumerRoles).
    ConsumerRole,

    // The part of the consumer's email after the @, lower-cased.
    EmailDomain,

    // When the triggering event happened (UTC).
    OccurredAt
}
