using System.Globalization;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs.Parsing;

// Maps raw header/string rows (from SupportCatalogueFileReader) into typed ParsedNDISSupportItemRow
// instances, using the exact column headers from the NDIS Support Catalogue's "Current Support
// Items" sheet (see NDIS-Support-Catalogue-2024-25-ER-diagram.mmd at the repo root). Header names
// are matched verbatim, including inconsistent casing/punctuation in the source workbook (e.g. the
// trailing "." on "Short Notice Cancellations.").
internal static class SupportCatalogueRowMapper
{
    // Column order matches NDISSupportJurisdiction's declaration order exactly.
    private static readonly (string Header, NDISSupportJurisdiction Jurisdiction)[] JurisdictionColumns =
    [
        ("ACT", NDISSupportJurisdiction.ACT),
        ("NSW", NDISSupportJurisdiction.NSW),
        ("NT", NDISSupportJurisdiction.NT),
        ("QLD", NDISSupportJurisdiction.QLD),
        ("SA", NDISSupportJurisdiction.SA),
        ("TAS", NDISSupportJurisdiction.TAS),
        ("VIC", NDISSupportJurisdiction.VIC),
        ("WA", NDISSupportJurisdiction.WA),
        ("Remote", NDISSupportJurisdiction.Remote),
        ("Very Remote", NDISSupportJurisdiction.VeryRemote)
    ];

    private static readonly string[] RequiredHeaders =
    [
        "Support Item Number", "Support Item Name", "Registration Group Number", "Registration Group Name",
        "Support Category Number", "Support Category Name", "Support Category Name (PACE)", "Unit", "Quote",
        "Start date", "End Date", "Type"
    ];

    // Run once against the first row before mapping any data, so a wrong file/sheet fails fast
    // with one clear message instead of one confusing error per row.
    public static string ValidateHeaders(IReadOnlyDictionary<string, string> firstRow)
    {
        var missing = RequiredHeaders.Where(h => !firstRow.ContainsKey(h)).ToList();
        return missing.Count > 0
            ? $"Missing required column(s): {string.Join(", ", missing)}."
            : null;
    }

    public static (ParsedNDISSupportItemRow Row, string Error) Map(IReadOnlyDictionary<string, string> row)
    {
        var supportItemNumber = GetValue(row, "Support Item Number");
        if (string.IsNullOrWhiteSpace(supportItemNumber))
        {
            return (null, "Support Item Number is required.");
        }

        var registrationGroupNumber = GetValue(row, "Registration Group Number");
        if (string.IsNullOrWhiteSpace(registrationGroupNumber))
        {
            return (null, $"'{supportItemNumber}': Registration Group Number is required.");
        }

        var rawUnit = GetValue(row, "Unit");
        if (!Enum.TryParse<NDISSupportUnit>(rawUnit.Trim(), ignoreCase: true, out var unit))
        {
            return (null, $"'{supportItemNumber}': Unit '{rawUnit}' is not a recognized unit code.");
        }

        if (!int.TryParse(GetValue(row, "Support Category Number"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var supportCategoryNumber))
        {
            return (null, $"'{supportItemNumber}': Support Category Number is not a valid integer.");
        }

        if (!TryParseNdisDate(GetValue(row, "Start date"), out var startDate))
        {
            return (null, $"'{supportItemNumber}': Start date is not a valid date (expected yyyyMMdd).");
        }

        if (!TryParseNdisDate(GetValue(row, "End Date"), out var endDate))
        {
            return (null, $"'{supportItemNumber}': End Date is not a valid date (expected yyyyMMdd).");
        }

        var prices = new Dictionary<NDISSupportJurisdiction, decimal?>();
        foreach (var (header, jurisdiction) in JurisdictionColumns)
        {
            var raw = GetValue(row, header);
            if (string.IsNullOrWhiteSpace(raw))
            {
                prices[jurisdiction] = null;
                continue;
            }

            if (!decimal.TryParse(raw.Replace("$", string.Empty).Replace(",", string.Empty), NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
            {
                return (null, $"'{supportItemNumber}': price for '{header}' is not a valid number.");
            }

            prices[jurisdiction] = price;
        }

        var parsed = new ParsedNDISSupportItemRow
        {
            SupportItemNumber = supportItemNumber,
            SupportItemName = GetValue(row, "Support Item Name"),
            RegistrationGroupNumber = registrationGroupNumber,
            RegistrationGroupName = GetValue(row, "Registration Group Name"),
            SupportCategoryNumber = supportCategoryNumber,
            SupportCategoryName = GetValue(row, "Support Category Name"),
            SupportCategoryNamePace = GetValue(row, "Support Category Name (PACE)"),
            Unit = unit,
            RequiresQuote = string.Equals(GetValue(row, "Quote"), "Yes", StringComparison.OrdinalIgnoreCase),
            StartDate = startDate,
            EndDate = endDate,
            Type = GetValue(row, "Type"),
            NonFaceToFaceProvision = ParseFlag(GetValue(row, "Non-Face-to-Face Support Provision")),
            ProviderTravel = ParseFlag(GetValue(row, "Provider Travel")),
            ShortNoticeCancellations = ParseFlag(GetValue(row, "Short Notice Cancellations.")),
            NdiaRequestedReports = ParseFlag(GetValue(row, "NDIA Requested Reports")),
            IrregularSilSupports = ParseFlag(GetValue(row, "Irregular SIL Supports")),
            Prices = prices
        };

        return (parsed, null);
    }

    private static string GetValue(IReadOnlyDictionary<string, string> row, string header)
        => row.TryGetValue(header, out var value) ? value : string.Empty;

    // Source values are Y / N / NA; NA (and anything else unrecognized) maps to null.
    private static bool? ParseFlag(string value)
    {
        return value?.Trim().ToUpperInvariant() switch
        {
            "Y" => true,
            "N" => false,
            _ => null
        };
    }

    private static bool TryParseNdisDate(string value, out DateTime date)
    {
        // AssumeUniversal + AdjustToUniversal: yields Kind=Utc (midnight UTC on the parsed date)
        // rather than Kind=Unspecified -- Npgsql rejects writing Unspecified-Kind DateTimes to a
        // "timestamp with time zone" column.
        return DateTime.TryParseExact(
            value?.Trim(),
            "yyyyMMdd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out date);
    }
}
