using System.ComponentModel.DataAnnotations;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Storage.Options;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Validations;

// A file for the file store: any type, up to the active storage provider's configured limit
// (StorageOptions.MaxSizeBytes).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class StoredFileAttribute : UploadedFileAttribute
{
    protected override long MaxSizeBytes(ValidationContext validationContext)
        => validationContext.GetRequiredService<StorageOptions>().MaxSizeBytes;
}
