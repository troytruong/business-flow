namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.PublicSite.NDISSupportCategories.Models.Responses.DTOs.NDISSupportCategoryItemResult.
public sealed class NDISSupportCategoryDto
{
    public Guid Id { get; set; }
    public int SupportCategoryNumber { get; set; }
    public string SupportCategoryName { get; set; } = string.Empty;
    public string SupportCategoryNamePace { get; set; } = string.Empty;

    // "Core"/"CapacityBuilding"/"Capital"/"Recurring" -- see CmsBlazor.Database.Cms.Enums.NDISSupportBudgetType.
    // Null when the category isn't (yet) mapped to a budget type (the API sends JSON null, not "").
    public string? SupportBudgetCode { get; set; }

    // Display label for SupportBudgetCode (e.g. "Capacity Building"), empty when unmapped.
    public string SupportBudgetTypeName { get; set; } = string.Empty;
}
