using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// How a condition compares its field with its value(s). Is/IsNot/Before/After take exactly one
// value; IsAnyOf/IsNoneOf take one or more.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignConditionOperator
{
    Is,
    IsNot,
    IsAnyOf,
    IsNoneOf,
    Before,
    After
}
