using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Requests;

public sealed class CreateNDISSupportItemRequest : IValidatableObject
{
    [RequiredText]
    public string SupportItemNumber { get; set; } = string.Empty;

    [RequiredText]
    public string SupportItemName { get; set; } = string.Empty;

    [RequiredId("NDISRegistrationGroupId is required.")]
    public Guid NDISRegistrationGroupId { get; set; }

    [RequiredId("NDISSupportCategoryId is required.")]
    public Guid NDISSupportCategoryId { get; set; }

    public NDISSupportUnit Unit { get; set; }
    public bool RequiresQuote { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Type { get; set; } = string.Empty;
    public NDISSupportCatalogueStatus CatalogueStatus { get; set; } = NDISSupportCatalogueStatus.Current;
    public bool? NonFaceToFaceProvision { get; set; }
    public bool? ProviderTravel { get; set; }
    public bool? ShortNoticeCancellations { get; set; }
    public bool? NdiaRequestedReports { get; set; }
    public bool? IrregularSilSupports { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
        {
            yield return new ValidationResult("EndDate must not be earlier than StartDate.", [nameof(EndDate)]);
        }
    }
}
