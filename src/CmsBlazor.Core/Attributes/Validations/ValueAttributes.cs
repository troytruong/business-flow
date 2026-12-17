using System.ComponentModel.DataAnnotations;

namespace CmsBlazor.Core.Attributes.Validations;

// An id that must be given -- Guid.Empty is "not given".
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class RequiredIdAttribute(string message) : ValidationAttribute(message)
{
    public override bool IsValid(object value) => value is Guid id && id != Guid.Empty;
}

// A whole number greater than zero (points, credits, quantities counted in ones).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class PositiveWholeNumberAttribute(string message) : ValidationAttribute(message)
{
    public override bool IsValid(object value) => value switch
    {
        null => true,
        decimal number => number > 0 && number == decimal.Truncate(number),
        int number => number > 0,
        long number => number > 0,
        _ => false
    };
}

// A number greater than zero.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class PositiveAttribute(string message) : ValidationAttribute(message)
{
    public override bool IsValid(object value) => value switch
    {
        null => true,
        decimal number => number > 0,
        int number => number > 0,
        long number => number > 0,
        double number => number > 0,
        _ => false
    };
}

// A number that is zero or more, when given.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NotNegativeAttribute(string message) : ValidationAttribute(message)
{
    public override bool IsValid(object value) => value switch
    {
        null => true,
        decimal number => number >= 0,
        int number => number >= 0,
        long number => number >= 0,
        double number => number >= 0,
        _ => false
    };
}

// A list that must have at least one item.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NotEmptyListAttribute(string message) : ValidationAttribute(message)
{
    public override bool IsValid(object value) => value is System.Collections.ICollection { Count: > 0 };
}

// A consumer password, under the same policy Identity enforces on registration (at least 8
// characters, a digit, an upper- and a lower-case letter) -- for the paths that hash it directly.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class PasswordPolicyAttribute : LabelledValidationAttribute
{
    public PasswordPolicyAttribute()
        : this(null)
    {
    }

    public PasswordPolicyAttribute(string label)
        : base(label)
    {
    }

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var password = value as string;
        var error = string.IsNullOrWhiteSpace(password) ? $"{LabelFor(validationContext)} is required."
            : password.Length < 8 ? "Password must be at least 8 characters long."
            : !password.Any(char.IsDigit) ? "Password must contain at least one digit."
            : !password.Any(char.IsUpper) ? "Password must contain at least one uppercase letter."
            : !password.Any(char.IsLower) ? "Password must contain at least one lowercase letter."
            : null;
        return Result(error, validationContext);
    }
}
