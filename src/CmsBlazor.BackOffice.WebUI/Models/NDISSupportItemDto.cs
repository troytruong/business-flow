namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors NDISSupportItemItemResult. NDISSupportCategoryId/NDISRegistrationGroupId are raw Guids -- the API
// does not denormalize the category/group name onto a support item, so callers resolve those via
// a separate NDISSupportCategories/NDISRegistrationGroups lookup.
public sealed class NDISSupportItemDto
{
    public Guid Id { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public string SupportItemName { get; set; } = string.Empty;
    public Guid NDISRegistrationGroupId { get; set; }
    public Guid NDISSupportCategoryId { get; set; }
    public string Unit { get; set; } = string.Empty;
    public bool RequiresQuote { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Type { get; set; } = string.Empty;
    public string CatalogueStatus { get; set; } = string.Empty;
    public bool? NonFaceToFaceProvision { get; set; }
    public bool? ProviderTravel { get; set; }
    public bool? ShortNoticeCancellations { get; set; }
    public bool? NdiaRequestedReports { get; set; }
    public bool? IrregularSilSupports { get; set; }
}
