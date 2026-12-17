namespace CmsBlazor.BusinessCommands.Extensions;
// Text rules shared by every feature. A request's own fields are checked by annotations
// (CmsBlazor.Core.Attributes.Validations); RequireText is for text inside a value those can't reach
// -- it returns null when the value is valid, otherwise the message to fail with.
public static class StringExtensions
{
    public static string GenerateSlug(this string title)
    {
        return title
            .ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("--", "-")
            .Trim('-');
    }

    // Codes are how code finds things (ProductCodes, UnitTypeCodes, ...), so they are stored
    // upper-cased and trimmed, and compared that way.
    public static string NormalizeCode(this string code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    public static string RequireText(this string value, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return $"{label} is required.";
        }

        return value.Trim().Length > maxLength ? $"{label} must be at most {maxLength} characters." : null;
    }
}
