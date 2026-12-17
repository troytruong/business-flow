using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;

public sealed class EstimationSharedConsumerItemResult : BaseItemResult<EstimationSharedConsumerItemResult>
{
    public Guid? ConsumerId { get; set; }
    public string ConsumerFullName { get; set; } = string.Empty;
    public string ConsumerEmail { get; set; } = string.Empty;

    // True until the invited email registers and this row is resolved (backfilled) with a real
    // ConsumerId -- see EstimationSharedConsumerEntity's comment.
    public bool IsPending => ConsumerId == null;

    // Last time InviteSharedConsumerCommandHandler actually sent the invite email, or null if
    // the owner hasn't clicked "Invite" for this pending row yet. Deliberately no InviteToken here
    // -- that's the decline link's bearer credential and is never returned over the API, only ever
    // emailed directly to the invited address.
    public DateTime? InvitedDate { get; set; }
}
