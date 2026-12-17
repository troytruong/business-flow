using System.ComponentModel.DataAnnotations;

namespace CmsBlazor.Core.Attributes.Validations;

// A validation attribute whose messages name the field. The label defaults to the field's own name
// -- the request model's property, or the action parameter -- the same name its error is keyed by
// in the ValidationProblemDetails; pass one only when the message should read differently.
// ErrorMessage replaces the whole message.
public abstract class LabelledValidationAttribute(string label) : ValidationAttribute
{
    // The label given, else the name of the field being validated.
    protected string LabelFor(ValidationContext validationContext)
        => label ?? validationContext.MemberName ?? validationContext.DisplayName;

    // Success when `error` is null; otherwise the failure, keyed by the field (ErrorMessage wins).
    protected ValidationResult Result(string error, ValidationContext validationContext)
        => error == null
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage ?? error, validationContext.MemberName is { } member ? [member] : null);
}
