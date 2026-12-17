using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.Database.Cms.Entities;

// One consumer assigned (by the estimation's owner) to view that estimation -- see
// EstimationEntity.ConsumerId for the owner, and ShareConsumerToEstimationCommandHandler for
// where a row here gets created. Consumer identity is denormalized the same way the owner's is
// (ConsumerFullName/ConsumerEmail alongside ConsumerId) since ConsumerIdentityEntity lives in a
// separate database. Not ISoftDeletable -- this is a pure membership link with no history value of
// its own; removing an sharing (RemoveSharedConsumerFromEstimationCommand) hard-deletes the row.
//
// ConsumerId is nullable to represent a PENDING invite -- the owner assigned an email with no
// matching registered consumer yet. ConsumerFullName stays empty until the row resolves.
// GetMyEstimationsQueryHandler/GetEstimationByIdQueryHandler match a pending row by ConsumerEmail
// against the caller's own email once they do register, and backfill ConsumerId/ConsumerFullName
// at that point -- there's no separate "resolve on registration" step, since Identity.WebApi (where
// registration happens) never touches Database.Cms.
//
// Assigning a pending email no longer emails anything by itself -- InviteSharedConsumerCommandHandler
// is the owner-triggered, repeatable action that actually sends the invite (see its own comment).
// InviteToken/InvitedDate exist only to support that: InviteToken is generated once, when a pending
// row is created, and reused across resends; it's the opaque credential embedded in both the
// register link and the decline link (DeclineEstimationSharingCommandHandler), and is
// deliberately never exposed on EstimationSharedConsumerItemResult -- only ever emailed directly
// to the invited address. Both stay null for a row created with a real ConsumerId, since there was
// never anything to invite.
public class EstimationSharedConsumerEntity : BaseEntity
{
    public Guid EstimationId { get; set; }
    public EstimationEntity Estimation { get; set; }

    public Guid? ConsumerId { get; set; }
    public string ConsumerFullName { get; set; } = string.Empty;
    public string ConsumerEmail { get; set; } = string.Empty;

    public string InviteToken { get; set; }
    public DateTime? InvitedDate { get; set; }
}
