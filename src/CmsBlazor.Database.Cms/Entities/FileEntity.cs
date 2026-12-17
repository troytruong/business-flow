using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Database.Cms.Entities;

public class FileEntity : BaseEntity, ISoftDeletable, IChangedTrackable
{
    // Original uploaded file name, e.g. "brochure.pdf" — for display and the
    // Content-Disposition header on download. Never used as the storage key.
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeInBytes { get; set; }

    // Opaque key the file is stored under via IFileStorageService — generated at upload
    // time (Guid + original extension), never derived from user-supplied FileName, so a
    // malicious or colliding FileName can't affect the storage path.
    public string BlobName { get; set; } = string.Empty;

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    // IChangedTrackable
    public Guid? LastChangedTrackingId { get; set; }
}
