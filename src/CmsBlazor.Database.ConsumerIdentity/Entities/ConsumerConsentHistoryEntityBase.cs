using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Enums;

namespace CmsBlazor.Database.ConsumerIdentity.Entities;

// Shared shape for one consent type's append-only history log -- deliberately never mapped itself
// (ConsumerIdentityDbContext only calls modelBuilder.Entity<T>() on the concrete leaf types below),
// so each derived type gets its own physical table with these columns rather than a shared table
// with a discriminator. A row here is never updated or deleted -- every status change inserts a new
// row instead of mutating an old one.
public abstract class ConsumerConsentHistoryEntityBase : BaseEntity
{
    public Guid ConsumerId { get; set; }
    public ConsumerIdentityEntity Consumer { get; set; }

    public ConsumerConsentStatus Status { get; set; }

    // When the consumer actually made this choice -- distinct from BaseEntity.CreatedDate (when
    // this history row was written), even though today's only writer
    // (PublicSiteAuthController.Register) always sets it to the same instant as CreatedDate.
    public DateTime InteractionDate { get; set; }
}
