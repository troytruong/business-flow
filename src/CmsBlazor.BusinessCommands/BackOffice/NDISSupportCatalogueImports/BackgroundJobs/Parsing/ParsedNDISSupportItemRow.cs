using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs.Parsing;

// One successfully parsed, fully-typed row from a "Current Support Items" formatted file —
// intermediate shape between the raw header/string cells (SupportCatalogueFileReader) and the
// four NDIS entities the processor upserts.
internal sealed class ParsedNDISSupportItemRow
{
    public string SupportItemNumber { get; init; }
    public string SupportItemName { get; init; }
    public string RegistrationGroupNumber { get; init; }
    public string RegistrationGroupName { get; init; }
    public int SupportCategoryNumber { get; init; }
    public string SupportCategoryName { get; init; }
    public string SupportCategoryNamePace { get; init; }
    public NDISSupportUnit Unit { get; init; }
    public bool RequiresQuote { get; init; }
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public string Type { get; init; }
    public bool? NonFaceToFaceProvision { get; init; }
    public bool? ProviderTravel { get; init; }
    public bool? ShortNoticeCancellations { get; init; }
    public bool? NdiaRequestedReports { get; init; }
    public bool? IrregularSilSupports { get; init; }

    // Null when the item requires a quote (no fixed price limit) for that jurisdiction — always
    // has all 10 NDISSupportJurisdiction keys, matching NDISSupportItemPriceEntity's one-row-per-jurisdiction shape.
    public IReadOnlyDictionary<NDISSupportJurisdiction, decimal?> Prices { get; init; }
}
