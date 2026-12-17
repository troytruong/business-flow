namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.Database.Cms.Enums.NDISSupportJurisdiction's member names exactly (they're what
// NDISSupportItemPriceDto.Jurisdiction/NDISSupportItemPriceRecordDto.Jurisdiction/EstimationLineDto.Jurisdiction
// come back as over the wire) -- hardcoded here rather than referencing that project directly,
// since this WebUI talks to the APIs purely over HTTP and has no reference to the Database.*
// layer.
public static class NDISJurisdictions
{
    public static readonly (string Value, string Label)[] All =
    [
        ("ACT", "Australian Capital Territory"),
        ("NSW", "New South Wales"),
        ("NT", "Northern Territory"),
        ("QLD", "Queensland"),
        ("SA", "South Australia"),
        ("TAS", "Tasmania"),
        ("VIC", "Victoria"),
        ("WA", "Western Australia"),
        ("Remote", "Remote"),
        ("VeryRemote", "Very Remote"),
    ];

    public static string Label(string value) => All.FirstOrDefault(j => j.Value == value).Label ?? value;
}
