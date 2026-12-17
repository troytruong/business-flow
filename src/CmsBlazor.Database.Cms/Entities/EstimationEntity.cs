using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Database.Cms.Entities;

// A consumer's submitted batch of selected NDISSupportItemPrices — the header record that owns one
// or more EstimationSupportItemPrice lines. Owner identity is denormalized
// (OwnerId/OwnerFullName/OwnerEmail) rather than a real FK, since ConsumerIdentityEntity lives in
// a separate database (cms_consumer) — Postgres/EF can't enforce a cross-database foreign key,
// and this DB has no other way to answer "who owns this" without it. Any authenticated consumer
// may own one -- not to be confused with EstimationSharedConsumerEntity's own
// ConsumerId/ConsumerFullName/ConsumerEmail, which denormalize a consumer the owner has given
// view access to.
public class EstimationEntity : BaseEntity, ISoftDeletable
{
    public Guid OwnerId { get; set; }
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;

    // The consumer's own flag for pinning/starring this estimation; toggled independently of the
    // rest of the record (see UpdateEstimationFavouriteCommand). Defaults to false on submission.
    public bool IsFavourite { get; set; }

    // The owner's own custom label for this estimation (e.g. "Mom's NDIS Plan"), so My Estimates'
    // list is easier to tell apart than by CreatedDate alone. Null until the owner sets one (see
    // UpdateEstimationAliasNameCommand) -- there's no default derived from anything else.
    public string AliasName { get; set; }

    public ICollection<EstimationSupportItemPriceEntity> EstimationSupportItemPrices { get; set; } = new List<EstimationSupportItemPriceEntity>();

    // Consumers this estimation's owner has given view access to -- see
    // EstimationSharedConsumerEntity. Managed only by the owner (ShareConsumerToEstimation/
    // RemoveSharedConsumerFromEstimation), never by an assigned consumer themselves.
    public ICollection<EstimationSharedConsumerEntity> SharedConsumers { get; set; } = new List<EstimationSharedConsumerEntity>();

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
