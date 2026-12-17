namespace CmsBlazor.Storage.Interfaces;

// Cross-cutting blob storage abstraction, independent of any specific entity/DbContext.
// Callers own metadata (file name, content type, size) in their own database row; this
// service only ever deals with the raw bytes behind an opaque blob name.
public interface IFileStorageService
{
    Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken = default);

    // Returns null if the blob doesn't exist.
    Task<Stream> DownloadAsync(string blobName, CancellationToken cancellationToken = default);

    // No-ops if the blob doesn't exist (delete is idempotent).
    Task DeleteAsync(string blobName, CancellationToken cancellationToken = default);
}
