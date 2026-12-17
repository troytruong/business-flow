using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// Tracks one uploaded NDIS Support Catalogue file (CSV or XLSX, "Current Support Items" layout
// only) through async background processing into NDISSupportCategory/NDISRegistrationGroup/NDISSupportItem/
// NDISSupportItemPrice. The row itself never holds parsed data — only upload metadata and outcome.
public class NDISSupportCatalogueImportEntity : BaseEntity, ISoftDeletable
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;

    // Opaque key in IFileStorageService — same convention as FileEntity.BlobName.
    public string BlobName { get; set; } = string.Empty;

    public NDISSupportCatalogueImportStatus Status { get; set; } = NDISSupportCatalogueImportStatus.Pending;

    public int TotalRowCount { get; set; }
    public int SucceededRowCount { get; set; }
    public int FailedRowCount { get; set; }

    // Truncated summary of row-level failures, or the exception message for a Failed import.
    // Null while Pending/Processing, or when Completed with zero failed rows.
    public string ErrorMessage { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
