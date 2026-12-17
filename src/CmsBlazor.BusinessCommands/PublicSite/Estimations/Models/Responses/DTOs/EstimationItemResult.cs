using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;

public sealed class EstimationItemResult : BaseItemResult<EstimationItemResult>
{
    public Guid ConsumerId { get; set; }
    public string ConsumerFullName { get; set; } = string.Empty;
    public string ConsumerEmail { get; set; } = string.Empty;

    public bool IsFavourite { get; set; }

    // The owner's custom label for this estimation -- null until they set one. See
    // EstimationEntity.AliasName.
    public string AliasName { get; set; }

    // True when the requesting consumer is this estimation's owner (ConsumerId above) rather than
    // someone it's merely been assigned to -- the WebUI uses this to hide owner-only actions
    // (favourite, delete, managing SharedConsumers) for an assigned, non-owning viewer.
    public bool IsOwner { get; set; }

    public List<EstimationSupportItemPriceItemResult> Items { get; set; } = [];

    // Every NDISParticipant the owner has given view access to -- visible to the owner AND to
    // every assigned consumer (so a shared estimate shows who else can see it), but only the
    // owner can add/remove entries (ShareConsumerToEstimation/RemoveSharedConsumerFromEstimation).
    public List<EstimationSharedConsumerItemResult> SharedConsumers { get; set; } = [];
}
