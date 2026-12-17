using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BusinessCommands.Extensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Products.Validations;

// The catalogue rules the database can't express on its own -- shared by the product and variant
// handlers so the create and update paths can't drift. Each returns null when satisfied, otherwise
// the message to fail with. The text and code rules every feature uses are StringExtensions'.
public static class CatalogueRules
{
    // Prices are stored to 2 decimal places, and never finer than their currency allows.
    public static string ValidateAmount(decimal amount, int currencyDecimalPlaces, string currencyCode)
    {
        if (amount <= 0)
        {
            return "Price must be greater than zero.";
        }

        return decimal.Round(amount, currencyDecimalPlaces) != amount
            ? $"{currencyCode} prices have at most {currencyDecimalPlaces} decimal places."
            : null;
    }

    // Decision 11: a NEW variant needs exactly one non-empty value for every attribute of its product,
    // and none for anything else.
    public static string ValidateNewVariantValues(IReadOnlyCollection<Guid> productAttributeIds, IReadOnlyCollection<AttributeValueRequest> values)
    {
        values ??= [];

        if (values.Select(v => v.AttributeId).Distinct().Count() != values.Count)
        {
            return "Each attribute can have only one value.";
        }

        if (values.Any(v => !productAttributeIds.Contains(v.AttributeId)))
        {
            return "A variant can only have values for its product's attributes.";
        }

        if (productAttributeIds.Any(id => values.All(v => v.AttributeId != id)))
        {
            return "A variant needs a value for every attribute of its product.";
        }

        return ValidateValueTexts(values);
    }

    // On update, values are set per attribute; attributes not mentioned keep what they have (possibly
    // nothing, for an attribute assigned after the variant was created). An EMPTY value clears it --
    // how an attribute is emptied on every variant before it can be removed from the product.
    public static string ValidateUpdatedVariantValues(IReadOnlyCollection<Guid> productAttributeIds, IReadOnlyCollection<AttributeValueRequest> values)
    {
        values ??= [];

        if (values.Select(v => v.AttributeId).Distinct().Count() != values.Count)
        {
            return "Each attribute can have only one value.";
        }

        if (values.Any(v => !productAttributeIds.Contains(v.AttributeId)))
        {
            return "A variant can only have values for its product's attributes.";
        }

        return values.Any(v => (v.Value ?? string.Empty).Trim().Length > 512)
            ? "An attribute value must be at most 512 characters."
            : null;
    }

    private static string ValidateValueTexts(IEnumerable<AttributeValueRequest> values)
    {
        foreach (var value in values)
        {
            var error = value.Value.RequireText("An attribute value", 512);
            if (error != null)
            {
                return error;
            }
        }

        return null;
    }

    // Decision 12 (relaxed): no two variants of a product may carry exactly the same attribute
    // values, or nothing tells them apart. A variant with NO values -- every variant of a product
    // without attributes, or one whose values aren't filled in yet -- is told apart by its code
    // (unique within the product) and isn't compared, so a product without attributes can have any
    // number of variants. True when `values` would duplicate a sibling's.
    public static bool DuplicatesSibling(IEnumerable<IReadOnlyDictionary<Guid, string>> siblings, IReadOnlyDictionary<Guid, string> values)
        => values.Count > 0 && siblings.Any(s => SameValues(s, values));

    // Values compare trimmed and case-insensitively; a missing value counts as its own value.
    private static bool SameValues(IReadOnlyDictionary<Guid, string> left, IReadOnlyDictionary<Guid, string> right)
        => left.Count == right.Count
            && left.All(l => right.TryGetValue(l.Key, out var r)
                && string.Equals(l.Value.Trim(), r.Trim(), StringComparison.OrdinalIgnoreCase));
}
