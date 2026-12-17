using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;

public class CreatePageRequest
{
    [RequiredText]
    [StringLength(100, ErrorMessage = "Title must be between 50 and 100 characters.", MinimumLength = 50)]
    public string Title { get; set; } = string.Empty;

    [RequiredText]
    [StringLength(500, ErrorMessage = "Content must be between 50 and 500 characters.", MinimumLength = 50)]
    public string Content { get; set; } = string.Empty;

    public PageStatus Status { get; set; } = PageStatus.Draft;
}
