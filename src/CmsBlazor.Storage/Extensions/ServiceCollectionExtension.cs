using CmsBlazor.Storage.Interfaces;
using CmsBlazor.Storage.Options;
using CmsBlazor.Storage.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Storage.Extensions;

public static class ServiceCollectionExtension
{
    public static void AddAzureBlobFileStorage(this IServiceCollection services, AzureBlobStorageOptions options)
    {
        services.AddSingleton(options);
        // Also register against the shared base so provider-agnostic consumers (e.g.
        // UploadFileCommandHandler, which only needs MaxSizeBytes) don't have to depend on
        // whichever concrete provider happens to be active.
        services.AddSingleton<StorageOptions>(options);
        services.AddSingleton<IFileStorageService, AzureBlobFileStorageService>();
    }

    public static void AddLocalFileSystemStorage(this IServiceCollection services, FileSystemStorageOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<StorageOptions>(options);
        services.AddSingleton<IFileStorageService, LocalFileSystemStorageService>();
    }
}
