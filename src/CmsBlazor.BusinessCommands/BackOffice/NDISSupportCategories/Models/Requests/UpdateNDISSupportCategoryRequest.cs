using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Requests;

public sealed class UpdateNDISSupportCategoryRequest
{
    [Positive("SupportCategoryNumber must be a positive number.")]
    public int SupportCategoryNumber { get; set; }

    [RequiredText]
    public string SupportCategoryName { get; set; } = string.Empty;

    [RequiredText]
    public string SupportCategoryNamePace { get; set; } = string.Empty;
}
