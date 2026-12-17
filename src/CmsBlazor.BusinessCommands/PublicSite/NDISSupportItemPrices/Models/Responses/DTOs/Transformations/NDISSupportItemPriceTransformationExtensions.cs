using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItemPrices.Models.Responses.DTOs.Transformations;

public static class NDISSupportItemPriceTransformationExtensions
{
    public static IQueryable<NDISSupportItemPriceItemResult> ToItemResultQueryable(this IQueryable<NDISSupportItemPriceEntity> queryable)
    {
        return queryable.Select(entity => new NDISSupportItemPriceItemResult
        {
            Id = entity.Id,
            NDISSupportItemId = entity.NDISSupportItemId,
            Jurisdiction = entity.Jurisdiction,
            PriceLimit = entity.PriceLimit,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }
}
