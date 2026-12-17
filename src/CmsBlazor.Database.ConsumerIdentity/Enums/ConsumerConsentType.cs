using System.Text.Json.Serialization;

namespace CmsBlazor.Database.ConsumerIdentity.Enums;

// The catalog of things a consumer can consent to. Adding a new type here means adding a matching
// history entity/table (see ConsumerConsentHistoryEntityBase) and wiring it into whichever
// registration/profile flow collects it -- there's no admin UI to define new types at runtime.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerConsentType
{
    // Whether a BackOffice admin may contact this consumer by phone or email.
    AdminContact,

    // Acceptance of the current privacy policy/terms.
    PrivacyPolicy
}
