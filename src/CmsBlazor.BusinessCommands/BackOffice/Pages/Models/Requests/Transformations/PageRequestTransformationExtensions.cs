using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests.Transformations;
public static class PageRequestTransformationExtensions
{
    public static PageEntity ToPageEntity(this CreatePageRequest request)
    {
        return new PageEntity
        {
            Title = request.Title,
            Slug = request.Title.GenerateSlug(),
            Content = request.Content,
            Status = request.Status
        };
    }

    public static void UpdatePageEntity(this UpdatePageRequest request, PageEntity entity)
    {
        entity.Title = request.Title;
        entity.Slug = request.Title.GenerateSlug();
        entity.Content = request.Content;
        entity.Status = request.Status;
    }
}