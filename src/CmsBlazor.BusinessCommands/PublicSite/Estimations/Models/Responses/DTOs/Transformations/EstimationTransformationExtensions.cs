using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;

public static class EstimationTransformationExtensions
{
    // currentConsumerId sets IsOwner -- it isn't a property of the entity itself, only meaningful
    // relative to whoever's asking, so every caller must pass the requesting consumer's own id
    // (never another consumer's) even when that consumer isn't the owner.
    public static EstimationItemResult ToItemResult(this EstimationEntity entity, Guid currentConsumerId)
    {
        return new EstimationItemResult
        {
            Id = entity.Id,
            ConsumerId = entity.OwnerId,
            ConsumerFullName = entity.OwnerFullName,
            ConsumerEmail = entity.OwnerEmail,
            IsFavourite = entity.IsFavourite,
            AliasName = entity.AliasName,
            IsOwner = entity.OwnerId == currentConsumerId,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate,
            Items = entity.EstimationSupportItemPrices.Select(x => x.ToItemResult()).ToList(),
            SharedConsumers = entity.SharedConsumers.Select(x => x.ToItemResult()).ToList()
        };
    }

    public static EstimationSharedConsumerItemResult ToItemResult(this EstimationSharedConsumerEntity entity)
    {
        return new EstimationSharedConsumerItemResult
        {
            Id = entity.Id,
            ConsumerId = entity.ConsumerId,
            ConsumerFullName = entity.ConsumerFullName,
            ConsumerEmail = entity.ConsumerEmail,
            InvitedDate = entity.InvitedDate,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    // Reads the line's own snapshot columns — the LiveNDISSupportItemPrice navigation is NOT required
    // to be loaded (the values were frozen at selection time; see EstimationSupportItemPriceEntity).
    public static EstimationSupportItemPriceItemResult ToItemResult(this EstimationSupportItemPriceEntity entity)
    {
        return new EstimationSupportItemPriceItemResult
        {
            Id = entity.Id,
            LiveNDISSupportItemPriceId = entity.LiveNDISSupportItemPriceId,
            NDISSupportItemId = entity.NDISSupportItemId,
            SupportItemNumber = entity.SupportItemNumber,
            Jurisdiction = entity.Jurisdiction,
            PriceLimit = entity.PriceLimit,
            Quantity = entity.Quantity,
            Subtotal = entity.Subtotal,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }
}
