using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs.Parsing;

// Reads an uploaded NDIS Support Catalogue file — CSV or XLSX, "Current Support Items" sheet
// layout only — into raw header-name -> cell-value rows. Every cell value is normalized to its
// string form here (including numeric/date-typed XLSX cells), so SupportCatalogueRowMapper only
// ever has to parse strings, regardless of which format the row came from.
internal static class SupportCatalogueFileReader
{
    private const string ExpectedWorksheetName = "Current Support Items";

    public static IReadOnlyList<IReadOnlyDictionary<string, string>> ReadRows(Stream content, string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".csv" => ReadCsv(content),
            ".xlsx" => ReadXlsx(content),
            _ => throw new NotSupportedException($"Unsupported file extension '{extension}'.")
        };
    }

    private static IReadOnlyList<IReadOnlyDictionary<string, string>> ReadCsv(Stream content)
    {
        using var reader = new StreamReader(content);
        var lines = new List<string>();
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
            }
        }

        if (lines.Count == 0)
        {
            return [];
        }

        var headers = ParseCsvLine(lines[0]);
        var rows = new List<IReadOnlyDictionary<string, string>>(lines.Count - 1);
        for (var i = 1; i < lines.Count; i++)
        {
            var values = ParseCsvLine(lines[i]);
            var row = new Dictionary<string, string>(headers.Count);
            for (var c = 0; c < headers.Count; c++)
            {
                row[headers[c]] = c < values.Count ? values[c] : string.Empty;
            }

            rows.Add(row);
        }

        return rows;
    }

    // Minimal RFC4180-style parser: handles quoted fields, embedded commas, and "" as an escaped
    // quote. Does not support quoted fields spanning multiple physical lines.
    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
            }
            else
            {
                field.Append(c);
            }
        }

        fields.Add(field.ToString().Trim());
        return fields;
    }

    private static IReadOnlyList<IReadOnlyDictionary<string, string>> ReadXlsx(Stream content)
    {
        using var workbook = new XLWorkbook(content);
        var worksheet = workbook.Worksheets.TryGetWorksheet(ExpectedWorksheetName, out var named)
            ? named
            : workbook.Worksheet(1);

        var usedRows = worksheet.RowsUsed().ToList();
        if (usedRows.Count == 0)
        {
            return [];
        }

        var lastColumn = worksheet.LastColumnUsed().ColumnNumber();
        var headerRow = usedRows[0];
        var headers = new List<string>(lastColumn);
        for (var c = 1; c <= lastColumn; c++)
        {
            headers.Add(CellToString(headerRow.Cell(c)));
        }

        var rows = new List<IReadOnlyDictionary<string, string>>(usedRows.Count - 1);
        for (var r = 1; r < usedRows.Count; r++)
        {
            var xlRow = usedRows[r];
            var row = new Dictionary<string, string>(headers.Count);
            for (var c = 0; c < headers.Count; c++)
            {
                row[headers[c]] = CellToString(xlRow.Cell(c + 1));
            }

            rows.Add(row);
        }

        return rows;
    }

    private static string CellToString(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return string.Empty;
        }

        return cell.DataType switch
        {
            XLDataType.DateTime => cell.GetDateTime().ToString("yyyyMMdd"),
            XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
            _ => cell.GetString().Trim()
        };
    }
}
