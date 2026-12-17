using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// What a campaign reward event gives the consumer.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RewardType
{
    // A whole number of credits, paid out by a Reward transaction from the campaign's funder.
    GrantCredits
}
