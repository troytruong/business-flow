using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.PublicSite.ConsumerProfile.Models.Requests;

// Only FullName is self-service editable -- Email/ClientId/Id are identity/business
// identifiers, not something a consumer changes from their own profile page.
public sealed class UpdateConsumerProfileRequest
{
    // At most 256 -- ConsumerIdentityDbContext's own HasMaxLength(256) on FullName.
    [RequiredText(256)]
    public string FullName { get; set; } = string.Empty;
}
