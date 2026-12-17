namespace CmsBlazor.Storage.Options;

public sealed class AzureBlobStorageOptions: StorageOptions
{
    // Azure Storage connection string. For local dev, point this at Azurite
    // ("UseDevelopmentStorage=true") — see appsettings.json.
    public string ConnectionString { get; set; } = string.Empty;

    public string ContainerName { get; set; } = string.Empty;
}
