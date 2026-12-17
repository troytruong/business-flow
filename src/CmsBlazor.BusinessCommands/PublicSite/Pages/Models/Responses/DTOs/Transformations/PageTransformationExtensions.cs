using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs.Transformations;

public static class PageTransformationExtensions
{
    public static PageItemResult ToItemResult(this PageEntity entity)
    {
        return new PageItemResult
        {
            Id = entity.Id,
            Title = entity.Title,
            Slug = entity.Slug,
            Content = entity.Content,
            Status = entity.Status,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        };
    }

    public static IQueryable<PageItemResult> ToItemResultQueryable(this IQueryable<PageEntity> queryable)
    {
        return queryable.Select(entity => new PageItemResult
        {
            Id = entity.Id,
            Title = entity.Title,
            Slug = entity.Slug,
            Content = entity.Content,
            Status = entity.Status,
            CreatedDate = entity.CreatedDate,
            ModifiedDate = entity.ModifiedDate
        });
    }
}
