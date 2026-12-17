---
name: files-storage
description: Work on file storage — the CmsBlazor.Storage IFileStorageService abstraction (Azure Blob or local filesystem, chosen by config), the BackOffice Files feature (upload, list, get, download, soft delete), and any feature that stores a blob (catalogue imports, estimation PDFs). Use when changing uploads/downloads, storage providers or options, or FileEntity.
---

## Storage abstraction — `src/CmsBlazor.Storage` (leaf project, no references)

- `Interfaces/IFileStorageService` — `UploadAsync` / `DownloadAsync` / `DeleteAsync`. Everything
  above depends on the interface only.
- Implementations: `Services/AzureBlobFileStorageService` (`Azure.Storage.Blobs`) and
  `Services/LocalFileSystemStorageService` (disk under `RootPath`; rejects absolute paths and
  `../` in `blobName`).
- **Provider is a config choice**: each host's `Program.cs` branches on
  `FileStorage:StorageProvider` (`"AzureBlob"` → `AddAzureBlobFileStorage`, `"FileSystem"` →
  `AddLocalFileSystemStorage`) and binds the `FileStorage` section. The branch has no `else` — an
  unknown value registers nothing and every file endpoint fails at DI resolution. A new provider
  extends that branch in **both** BackOffice.WebApi and PublicSite.WebApi.
- Options: each `Add*` registers its options twice — concrete (`AzureBlobStorageOptions` /
  `FileSystemStorageOptions`) and the abstract base **`StorageOptions`** (`MaxSizeBytes`,
  `StorageProvider`). Shared code injects `StorageOptions` only; injecting a provider-specific
  type breaks the host whenever config selects the other provider.
- Docker dev uses `FileSystem` with a shared `cms-storage` volume at `/app/CmsBlazorStorage`
  (BackOffice + PublicSite). Note: `BackOffice.WebApi` `appsettings.json` commits a live Azure
  Storage key — known debt, don't add more.

## Files feature — `BusinessCommands/BackOffice/Files`, `FilesController`

Route `api/files/v1`, `[CmsBackOfficeAuthorize(Admin, Editor, Author)]`: `GET`, `GET {id}`,
`POST` (multipart upload), `DELETE {id}`, `GET {id}/download`.

- `FileEntity` (`Database.Cms`, `Files`) stores **metadata only**: `FileName`, `ContentType`,
  `SizeInBytes`, unique `BlobName`. Bytes never touch Postgres.
- `BlobName` is always generated `{Guid}{extension}` — never derived from the client file name.
- `UploadFileCommandHandler`: the file arrives validated by the controller parameter's `[StoredFile]`
  (`Files/Validations/StoredFileAttribute` — an `[UploadedFile]` whose size limit is
  `StorageOptions.MaxSizeBytes`, read from the `ValidationContext`); upload the
  blob **before** opening the transaction (orphan blob acceptable; row without blob is not), then
  insert the row.
- `DeleteFileCommand` soft-deletes the row only; blobs are never purged.
- **`GetFileDownloadQueryHandler` / `FileDownloadResult` is the one handler that returns a plain
  class (`Content` stream, `ContentType`, `FileName`)** and doesn't inherit `BaseHandler`; the
  controller returns `File(...)` or 404 when the handler returns `null`. Don't copy this where a
  JSON envelope fits.

## Front-end & tests

No WebUI page consumes the Files API yet (catalogue imports upload through their own endpoint).
Tests: `tests/CmsBlazor.E2E.Tests/BackOffice/FilesControllerTests.cs`.
