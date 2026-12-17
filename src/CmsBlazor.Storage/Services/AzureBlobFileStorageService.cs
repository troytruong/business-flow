using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using CmsBlazor.Storage.Interfaces;
using CmsBlazor.Storage.Options;

namespace CmsBlazor.Storage.Services;

public sealed class AzureBlobFileStorageService : IFileStorageService
{
    private readonly BlobContainerClient _containerClient;

    public AzureBlobFileStorageService(AzureBlobStorageOptions options)
    {
        _containerClient = new BlobContainerClient(options.ConnectionString, options.ContainerName);
    }

    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        await _containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var blobClient = _containerClient.GetBlobClient(blobName);
        await blobClient.UploadAsync(
            content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } },
            cancellationToken);
    }

    public async Task<Stream> DownloadAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(blobName);
        if (!await blobClient.ExistsAsync(cancellationToken))
        {
            return null;
        }

        // Buffer fully into memory rather than returning the SDK's live response stream —
        // this stream crosses the MediatR handler -> controller boundary, and a fully
        // buffered MemoryStream has no dependency on the BlobClient's connection lifetime.
        var buffer = new MemoryStream();
        await blobClient.DownloadToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        return buffer;
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        var blobClient = _containerClient.GetBlobClient(blobName);
        await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }
}
