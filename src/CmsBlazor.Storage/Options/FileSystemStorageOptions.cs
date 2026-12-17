namespace CmsBlazor.Storage.Options;

public sealed class FileSystemStorageOptions: StorageOptions
{
    // Absolute (or relative-to-content-root) directory files are written under. Created on
    // startup if it doesn't already exist.
    public string RootPath { get; set; } = string.Empty;
}
