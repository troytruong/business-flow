using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Enums;

namespace CmsBlazor.Database.ConsumerIdentity.Entities;

// A one-time email code, originally for the forgot-password flow only, now also backing
// registration email verification (see ConsumerRegistrationVerificationService). Never stores the
// plaintext code -- only CodeHash (SHA-256), the same "compare hashes, never the secret itself"
// convention as PartnerEntity.SecretHash. IsUsed flips true on the first successful verification;
// a code is checked for IsUsed AND ExpiresAt AND Purpose together, so neither an expired nor an
// already-consumed code can be replayed, and a code for the wrong step (see ConsumerOtpPurpose)
// can't be reused across steps.
public class ConsumerOtpEntity : BaseEntity
{
    // Nullable because a registration OTP (RegistrationEmailOtp/RegistrationEmailVerified) is
    // issued BEFORE any ConsumerIdentityEntity exists -- every other purpose still sets this to a
    // real consumer id. Never a foreign key (see ConsumerIdentityDbContext) so this widening needed
    // no relationship change.
    public Guid? ConsumerId { get; set; }
    public string Email { get; set; } = string.Empty;
    public ConsumerOtpPurpose Purpose { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
}
