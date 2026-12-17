namespace CmsBlazor.Database.ConsumerIdentity.Entities;

// One row per change to a consumer's ConsumerConsentType.AdminContact status -- see
// ConsumerConsentHistoryEntityBase for why this is its own table rather than a shared one.
public class ConsumerAdminContactConsentHistoryEntity : ConsumerConsentHistoryEntityBase
{
}
