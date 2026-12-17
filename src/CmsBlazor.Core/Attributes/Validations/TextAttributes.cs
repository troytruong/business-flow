using System.ComponentModel.DataAnnotations;

namespace CmsBlazor.Core.Attributes.Validations;

// Text that must be there: not null or blank, and -- when maxLength is given -- at most that long
// once trimmed (values are stored trimmed).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class RequiredTextAttribute : LabelledValidationAttribute
{
    private readonly int _maxLength;

    public RequiredTextAttribute(int maxLength = 0)
        : this(null, maxLength)
    {
    }

    public RequiredTextAttribute(string label, int maxLength = 0)
        : base(label)
    {
        _maxLength = maxLength;
    }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var text = value as string;
        var label = LabelFor(validationContext);
        var error = string.IsNullOrWhiteSpace(text) ? $"{label} is required."
            : _maxLength > 0 && text.Trim().Length > _maxLength ? $"{label} must be at most {_maxLength} characters."
            : null;
        return Result(error, validationContext);
    }
}

// Text that may be left out, but is at most maxLength once trimmed when given. NotBlank: left out
// means null -- text that IS given (e.g. a new name, where null keeps the old one) can't be blank.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class OptionalTextAttribute : LabelledValidationAttribute
{
    private readonly int _maxLength;

    public OptionalTextAttribute(int maxLength)
        : this(null, maxLength)
    {
    }

    public OptionalTextAttribute(string label, int maxLength)
        : base(label)
    {
        _maxLength = maxLength;
    }

    public bool NotBlank { get; set; }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var label = LabelFor(validationContext);
        var error = value is not string text ? null
            : NotBlank && string.IsNullOrWhiteSpace(text) ? $"{label} can't be blank."
            : text.Trim().Length > _maxLength ? $"{label} must be at most {_maxLength} characters."
            : null;
        return Result(error, validationContext);
    }
}

// A code -- how code finds things (ProductCodes, UnitTypeCodes, ...): required, at most maxLength
// once trimmed and upper-cased, letters, digits, '_' and '-' only (it ends up in URLs, config and
// code constants).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class CodeAttribute : LabelledValidationAttribute
{
    private readonly int _maxLength;

    public CodeAttribute(int maxLength)
        : this(null, maxLength)
    {
    }

    public CodeAttribute(string label, int maxLength)
        : base(label)
    {
        _maxLength = maxLength;
    }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var code = ((value as string) ?? string.Empty).Trim().ToUpperInvariant();
        var label = LabelFor(validationContext);
        var error = code.Length == 0 ? $"{label} is required."
            : code.Length > _maxLength ? $"{label} must be at most {_maxLength} characters."
            : !code.All(c => char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-') ? $"{label} may contain only letters, digits, '_' and '-'."
            : null;
        return Result(error, validationContext);
    }
}
