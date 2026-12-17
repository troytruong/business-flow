using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CmsBlazor.Core.Attributes.Validations;

// An uploaded file: present and not empty, with a file name, of an allowed extension (when any are
// given) and no bigger than the limit (when there is one). Put it on the action's IFormFile
// parameter. A limit that comes from configuration overrides MaxSizeBytes(context).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public class UploadedFileAttribute(long maxSizeBytes = 0, params string[] allowedExtensions) : ValidationAttribute
{
    protected virtual long MaxSizeBytes(ValidationContext validationContext) => maxSizeBytes;

    protected override ValidationResult IsValid(object value, ValidationContext validationContext)
    {
        var file = value as IFormFile;
        var limit = MaxSizeBytes(validationContext);
        var extension = Path.GetExtension(file?.FileName ?? string.Empty).ToLowerInvariant();

        var error = file == null || file.Length == 0 ? "A non-empty file is required."
            : string.IsNullOrWhiteSpace(file.FileName) ? "The uploaded file must have a file name."
            : allowedExtensions.Length > 0 && !allowedExtensions.Contains(extension)
                ? $"Unsupported file type '{extension}'. Only {string.Join(" and ", allowedExtensions)} are accepted."
            : limit > 0 && file.Length > limit ? $"File exceeds the maximum allowed size of {limit:N0} bytes."
            : null;

        return error == null
            ? ValidationResult.Success
            : new ValidationResult(ErrorMessage ?? error, validationContext.MemberName is { } member ? [member] : null);
    }
}
