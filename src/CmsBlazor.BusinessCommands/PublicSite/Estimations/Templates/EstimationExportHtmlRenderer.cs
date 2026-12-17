using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using CmsBlazor.Core.Extensions;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Templates;

// Renders an EstimationEntity into the HTML document that ExportEstimationCommandHandler hands
// to IHtmlToPdfRenderer -- the "specific HTML template" the PDF is generated from. Four embedded
// resources (Templates/EstimationExportTemplate.html, EstimationExportBudgetTypeSection.html,
// EstimationExportCategorySection.html, EstimationExportLineRow.html) are combined via plain
// token substitution into ONE continuous <table> (matching the WebUI's own selected-items table
// on EstimateTool/EstimateDetail): the shell owns the single <table>/<thead> and has one
// {{BUDGET_TYPES_HTML}} slot inside its <tbody>, filled by one budget-type section per group
// (Core/Capacity Building/Capital/Recurring, matching NDISCategoryDropdown's grouping) -- each of
// which renders its own group-header <tr> plus a {{CATEGORIES_HTML}} slot, filled by one
// category-section render per group nested inside it (its own group-header <tr> plus a
// {{ROWS_HTML}} slot filled by one line-row <tr> per line), followed by a subtotal <tr> at both
// the category and budget-type level.
public static class EstimationExportHtmlRenderer
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-AU");

    // Derived from NDISSupportBudgetType itself (declaration order: Core, CapacityBuilding,
    // Capital, Recurring) rather than a hand-written string array, so this can never drift out of
    // sync with the actual enum -- same convention as NDISCategoryDropdown, but that WebUI-side
    // copy has to hardcode its own copy of these names since it has no reference to this enum type
    // (headless boundary). An unmapped category's "Other" group is sorted last (GetDescription's
    // fallback never produces "Other" for a real member, so no collision).
    private static readonly string[] BudgetTypeOrder = Enum.GetValues<NDISSupportBudgetType>()
        .Select(v => v.GetDescription())
        .ToArray();

    private static readonly string ShellTemplate = ReadEmbeddedTemplate("EstimationExportTemplate.html");
    private static readonly string BudgetTypeSectionTemplate = ReadEmbeddedTemplate("EstimationExportBudgetTypeSection.html");
    private static readonly string CategorySectionTemplate = ReadEmbeddedTemplate("EstimationExportCategorySection.html");
    private static readonly string LineRowTemplate = ReadEmbeddedTemplate("EstimationExportLineRow.html");

    public static string Render(
        EstimationEntity estimation,
        IReadOnlyDictionary<string, (string CategoryNamePace, string BudgetTypeName)> itemNumberToCategoryInfo,
        IReadOnlyDictionary<string, string> itemNumberToItemName)
    {
        var budgetGroups = estimation.EstimationSupportItemPrices
            .GroupBy(line => itemNumberToCategoryInfo.GetValueOrDefault(line.SupportItemNumber, (CategoryNamePace: "Uncategorised", BudgetTypeName: "Other")).BudgetTypeName)
            .OrderBy(g => Array.IndexOf(BudgetTypeOrder, g.Key) is var idx && idx >= 0 ? idx : int.MaxValue);

        var budgetTypesHtml = new StringBuilder();
        var total = 0m;

        foreach (var budgetGroup in budgetGroups)
        {
            var categoryGroups = budgetGroup
                .GroupBy(line => itemNumberToCategoryInfo.GetValueOrDefault(line.SupportItemNumber, (CategoryNamePace: "Uncategorised", BudgetTypeName: "Other")).CategoryNamePace)
                .OrderBy(g => g.Key);

            var categoriesHtml = new StringBuilder();
            var budgetTypeSubtotal = 0m;

            foreach (var group in categoryGroups)
            {
                var rowsHtml = new StringBuilder();
                var categorySubtotal = 0m;

                foreach (var line in group.OrderBy(l => l.SupportItemNumber))
                {
                    var itemName = itemNumberToItemName.GetValueOrDefault(line.SupportItemNumber, line.SupportItemNumber);
                    categorySubtotal += line.Subtotal ?? 0m;

                    rowsHtml.Append(LineRowTemplate
                        .Replace("{{ITEM_NAME}}", Encode(itemName))
                        .Replace("{{ITEM_NUMBER}}", Encode(line.SupportItemNumber))
                        .Replace("{{REGION}}", Encode(line.Jurisdiction.GetDescription()))
                        .Replace("{{PRICE}}", line.PriceLimit.HasValue ? FormatMoney(line.PriceLimit.Value) : "Quote required")
                        .Replace("{{QUANTITY}}", FormatQuantity(line.Quantity))
                        .Replace("{{SUBTOTAL}}", line.Subtotal.HasValue ? FormatMoney(line.Subtotal.Value) : "&mdash;"));
                }

                budgetTypeSubtotal += categorySubtotal;

                categoriesHtml.Append(CategorySectionTemplate
                    .Replace("{{CATEGORY_NAME}}", Encode(group.Key))
                    .Replace("{{ROWS_HTML}}", rowsHtml.ToString())
                    .Replace("{{CATEGORY_SUBTOTAL}}", FormatMoney(categorySubtotal)));
            }

            total += budgetTypeSubtotal;

            budgetTypesHtml.Append(BudgetTypeSectionTemplate
                .Replace("{{BUDGET_TYPE_NAME}}", Encode(budgetGroup.Key))
                .Replace("{{CATEGORIES_HTML}}", categoriesHtml.ToString())
                .Replace("{{BUDGET_TYPE_SUBTOTAL}}", FormatMoney(budgetTypeSubtotal)));
        }

        return ShellTemplate
            .Replace("{{CREATED_DATE}}", FormatDateTime(estimation.CreatedDate))
            .Replace("{{CONSUMER_NAME}}", Encode(estimation.OwnerFullName))
            .Replace("{{CONSUMER_EMAIL}}", Encode(estimation.OwnerEmail))
            .Replace("{{TOTAL_ITEMS}}", estimation.EstimationSupportItemPrices.Count.ToString(Culture))
            .Replace("{{BUDGET_TYPES_HTML}}", budgetTypesHtml.ToString())
            .Replace("{{TOTAL}}", FormatMoney(total))
            .Replace("{{GENERATED_AT}}", FormatDateTime(DateTime.UtcNow));
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string FormatMoney(decimal value) => value.ToString("C2", Culture);

    private static string FormatQuantity(decimal value) => value.ToString("0.##", Culture);

    private static string FormatDateTime(DateTime value) => value.ToString("d MMM yyyy, h:mm tt", Culture);

    private static string ReadEmbeddedTemplate(string resourceName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var fullName = assembly.GetManifestResourceNames()
            .First(n => n.EndsWith(resourceName, StringComparison.OrdinalIgnoreCase));
        using var stream = assembly.GetManifestResourceStream(fullName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
