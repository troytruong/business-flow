using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs.Transformations;

public static class NDISSupportCatalogueImportTransformationExtensions
{
    public static NDISSupportCatalogueImportItemResult ToItemResult(this NDISSupportCatalogueImportEntity entity)
    {
        return new NDISSupportCatalogueImportItemResult
        {
            Id = entity.Id,
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            Status = entity.Status,
            TotalRowCount = entity.TotalRowCount,
            SucceededRowCount = entity.SucceededRowCount,
            FailedRowCount = entity.FailedRowCount,
            ErrorMessage = entity.ErrorMessage,
            StartedAt = entity.StartedAt,
            CompletedAt = entity.CompletedAt,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    public static IQueryable<NDISSupportCatalogueImportItemResult> ToItemResultQueryable(this IQueryable<NDISSupportCatalogueImportEntity> queryable)
    {
        return queryable.Select(entity => new NDISSupportCatalogueImportItemResult
        {
            Id = entity.Id,
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            Status = entity.Status,
            TotalRowCount = entity.TotalRowCount,
            SucceededRowCount = entity.SucceededRowCount,
            FailedRowCount = entity.FailedRowCount,
            ErrorMessage = entity.ErrorMessage,
            StartedAt = entity.StartedAt,
            CompletedAt = entity.CompletedAt,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }
}
