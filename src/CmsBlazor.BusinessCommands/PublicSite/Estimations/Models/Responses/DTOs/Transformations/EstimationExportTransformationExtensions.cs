using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;

public static class EstimationExportTransformationExtensions
{
    public static EstimationExportItemResult ToItemResult(this EstimationExportEntity entity)
    {
        return new EstimationExportItemResult
        {
            Id = entity.Id,
            EstimationId = entity.EstimationId,
            Status = entity.Status,
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            SizeInBytes = entity.SizeInBytes,
            ErrorMessage = entity.ErrorMessage,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }
}
