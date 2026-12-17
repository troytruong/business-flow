using System.ComponentModel;
using System.Text.Json.Serialization;

namespace CmsBlazor.Database.Cms.Enums;

// Unit of measure from the NDIS Support Catalogue's "Unit" column. Member names are the exact
// codes used in the source workbook (confirmed against the full "Current Support Items" sheet —
// no other codes appear), so the automatic enum-to-string DB conversion round-trips unchanged.
// JsonStringEnumConverter matches NDISSupportJurisdiction's precedent — these are short fixed codes,
// meaningful as JSON strings ("H"), not as opaque integers.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportUnit
{
    [Description("Each")]
    E,
    [Description("Hour")]
    H,
    [Description("Day")]
    D,
    [Description("Week")]
    WK,
    [Description("Month")]
    MON,
    [Description("Year")]
    YR
}
