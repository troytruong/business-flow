using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.NDISSupportItems.Models.Responses.DTOs.Transformations;

public static class NDISSupportItemTransformationExtensions
{
    public static IQueryable<NDISSupportItemItemResult> ToItemResultQueryable(this IQueryable<NDISSupportItemEntity> queryable)
    {
        return queryable.Select(entity => new NDISSupportItemItemResult
        {
            Id = entity.Id,
            SupportItemNumber = entity.SupportItemNumber,
            SupportItemName = entity.SupportItemName,
            NDISRegistrationGroupId = entity.NDISRegistrationGroupId,
            NDISSupportCategoryId = entity.NDISSupportCategoryId,
            Unit = entity.Unit,
            RequiresQuote = entity.RequiresQuote,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            Type = entity.Type,
            CatalogueStatus = entity.CatalogueStatus,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate,
            Prices = entity.Prices.Select(p => new NDISSupportItemPriceDto
            {
                Jurisdiction = p.Jurisdiction,
                PriceLimit = p.PriceLimit
            }).ToList()
        });
    }
}
