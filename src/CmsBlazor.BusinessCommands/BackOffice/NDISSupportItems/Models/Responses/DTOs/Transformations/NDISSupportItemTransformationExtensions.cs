using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs.Transformations;

public static class NDISSupportItemTransformationExtensions
{
    public static NDISSupportItemItemResult ToItemResult(this NDISSupportItemEntity entity)
    {
        return new NDISSupportItemItemResult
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
            NonFaceToFaceProvision = entity.NonFaceToFaceProvision,
            ProviderTravel = entity.ProviderTravel,
            ShortNoticeCancellations = entity.ShortNoticeCancellations,
            NdiaRequestedReports = entity.NdiaRequestedReports,
            IrregularSilSupports = entity.IrregularSilSupports,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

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
            NonFaceToFaceProvision = entity.NonFaceToFaceProvision,
            ProviderTravel = entity.ProviderTravel,
            ShortNoticeCancellations = entity.ShortNoticeCancellations,
            NdiaRequestedReports = entity.NdiaRequestedReports,
            IrregularSilSupports = entity.IrregularSilSupports,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }
}
