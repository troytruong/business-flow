namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs.PageItemResult.
public sealed class PageDto
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    // "Draft" | "Published" | "Archived" -- CmsBlazor.Database.Cms.Enums.PageStatus.
    public string Status { get; set; } = string.Empty;
}

// Mirrors CreatePageRequest -- Title/Content each require 50-100 / 50-500 chars server-side.
public sealed class CreatePageRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
}

// Mirrors UpdatePageRequest.
public sealed class UpdatePageRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
}
