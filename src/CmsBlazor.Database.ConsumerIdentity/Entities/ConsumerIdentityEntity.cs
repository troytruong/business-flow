using CmsBlazor.Core.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.Database.ConsumerIdentity.Entities;

public class ConsumerIdentityEntity : IdentityUser<Guid>, IEntityIdentifier, ISoftDeletable
{
    public string FullName { get; set; } = string.Empty;

    // A human-facing business identifier, distinct from Id (the internal Guid PK) -- format
    // "ATS-{yyyyMMddHHmmss}-{6-digit sequence}", e.g. "ATS-20260809153045-000123". Generated once
    // at creation (ConsumerIdentityDbContext.GenerateNextConsumerClientIdAsync) by both consumer
    // creation paths -- CreateConsumerCommandHandler (BackOffice-created) and
    // PublicSiteAuthController.Register (self-service) -- and never changes afterward.
    public string ClientId { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public Guid? ModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
    public ICollection<ConsumerRoleEntity> Roles { get; set; } = new List<ConsumerRoleEntity>();

    // Set by ResetConsumerPasswordCommandHandler (BackOffice-admin-triggered reset, not the
    // self-service forgot-password flow). True until the consumer changes it themselves via
    // PublicSiteAuthController.ChangePassword, at which point both are cleared.
    public bool MustChangePassword { get; set; }

    // Only meaningful while MustChangePassword is true -- PublicSiteAuthController.Login rejects
    // the temporary password once this passes, rather than letting an admin-set password work
    // forever if the consumer never logs back in to change it.
    public DateTime? TemporaryPasswordExpiresAt { get; set; }

    // This consumer's CURRENT status per ConsumerConsentType (at most one row per type -- see
    // ConsumerConsentEntity). PublicSiteAuthController.Register writes one row per required consent
    // type at self-registration; BackOffice-created consumers (CreateConsumerCommandHandler) start
    // with none, since there's no self-service consent step in that path.
    public ICollection<ConsumerConsentEntity> Consents { get; set; } = new List<ConsumerConsentEntity>();
}
