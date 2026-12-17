using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Enums;

namespace CmsBlazor.Database.ConsumerIdentity.Entities;

// The consumer's CURRENT status for one ConsumerConsentType -- exactly one row per
// (ConsumerId, ConsentType) pair, enforced by a unique index (ConsumerIdentityDbContext), and
// overwritten in place whenever the consumer's answer changes. Every change is also appended to
// that type's own history table (see ConsumerConsentHistoryEntityBase) so this row is a fast
// "current state" read that never needs to scan history to answer "is this consumer opted in
// right now."
public class ConsumerConsentEntity : BaseEntity
{
    public Guid ConsumerId { get; set; }
    public ConsumerIdentityEntity Consumer { get; set; }

    public ConsumerConsentType ConsentType { get; set; }
    public ConsumerConsentStatus Status { get; set; }

    // When the consumer actually made this choice -- distinct from BaseEntity.CreatedDate/
    // ModifiedDate (when this row was written), even though today's only writer
    // (PublicSiteAuthController.Register) always sets it to the same instant as CreatedDate.
    public DateTime InteractionDate { get; set; }
}
