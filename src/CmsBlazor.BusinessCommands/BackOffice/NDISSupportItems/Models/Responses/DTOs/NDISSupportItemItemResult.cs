using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs;

public sealed class NDISSupportItemItemResult : BaseItemResult<NDISSupportItemItemResult>
{
    public string SupportItemNumber { get; set; } = string.Empty;
    public string SupportItemName { get; set; } = string.Empty;
    public Guid NDISRegistrationGroupId { get; set; }
    public Guid NDISSupportCategoryId { get; set; }
    public NDISSupportUnit Unit { get; set; }
    public bool RequiresQuote { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Type { get; set; } = string.Empty;
    public NDISSupportCatalogueStatus CatalogueStatus { get; set; }
    public bool? NonFaceToFaceProvision { get; set; }
    public bool? ProviderTravel { get; set; }
    public bool? ShortNoticeCancellations { get; set; }
    public bool? NdiaRequestedReports { get; set; }
    public bool? IrregularSilSupports { get; set; }
}
