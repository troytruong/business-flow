using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.PublicSite.Pages.Models.Responses.DTOs;
public sealed class PageItemResult : BaseItemResult<PageItemResult>
{
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public PageStatus Status { get; set; }
}