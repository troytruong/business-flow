using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs.Transformations;

public static class FileTransformationExtensions
{
    public static FileItemResult ToItemResult(this FileEntity entity)
    {
        return new FileItemResult
        {
            Id = entity.Id,
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            SizeInBytes = entity.SizeInBytes,
            DownloadUrl = BuildDownloadUrl(entity.Id),
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    public static IQueryable<FileItemResult> ToItemResultQueryable(this IQueryable<FileEntity> queryable)
    {
        return queryable.Select(entity => new FileItemResult
        {
            Id = entity.Id,
            FileName = entity.FileName,
            ContentType = entity.ContentType,
            SizeInBytes = entity.SizeInBytes,
            DownloadUrl = "/api/files/v1/" + entity.Id + "/download",
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }

    private static string BuildDownloadUrl(Guid id) => $"/api/files/v1/{id}/download";
}
