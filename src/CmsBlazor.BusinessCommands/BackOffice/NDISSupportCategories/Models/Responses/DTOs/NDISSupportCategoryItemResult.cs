using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Responses.DTOs;

public sealed class NDISSupportCategoryItemResult : BaseItemResult<NDISSupportCategoryItemResult>
{
    public int SupportCategoryNumber { get; set; }
    public string SupportCategoryName { get; set; } = string.Empty;
    public string SupportCategoryNamePace { get; set; } = string.Empty;

    // Null for a category number not (yet) mapped by NDISSupportBudgetTypeCategory -- see
    // NDISSupportCategoryEntity.SupportBudgetCode.
    public NDISSupportBudgetType? SupportBudgetCode { get; set; }

    // Display label for SupportBudgetCode (e.g. "Capacity Building"), empty when unmapped.
    public string SupportBudgetTypeName { get; set; } = string.Empty;
}
