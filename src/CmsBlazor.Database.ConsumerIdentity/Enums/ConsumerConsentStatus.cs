using System.Text.Json.Serialization;

namespace CmsBlazor.Database.ConsumerIdentity.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerConsentStatus
{
    OptIn,
    OptOut
}
