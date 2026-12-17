namespace CmsBlazor.Storage.Options;

public abstract class StorageOptions
{
    public string StorageProvider { get; set; } = string.Empty;

    // Enforced by UploadFileCommandHandler before the blob upload is attempted.
    public long MaxSizeBytes { get; set; } = 25 * 1024 * 1024;
}
