using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Requests;

public class UpdatePageRequest
{
    [RequiredText]
    public string Title { get; set; } = string.Empty;

    [RequiredText]
    public string Content { get; set; } = string.Empty;

    public PageStatus Status { get; set; }
}
