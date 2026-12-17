using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// The generated-PDF artifact for one Estimation. One export per estimation (get-or-create --
// ExportEstimationCommandHandler returns the existing row untouched if one already exists rather
// than regenerating). Bytes never touch Postgres -- only blob metadata is stored here, same
// convention as FileEntity.
//
// The row is created with Status=Pending (FileName/ContentType/BlobName still empty) BEFORE the
// PDF exists -- ExportEstimationCommandHandler only creates this row and enqueues a Hangfire job;
// EstimationExportProcessor does the actual render/upload and flips Status to Completed/Failed.
// Mirrors NDISSupportCatalogueImportEntity's Status/ErrorMessage/StartedAt/CompletedAt shape.
public class EstimationExportEntity : BaseEntity
{
    public Guid EstimationId { get; set; }
    public EstimationEntity Estimation { get; set; }

    public EstimationExportStatus Status { get; set; } = EstimationExportStatus.Pending;

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }

    // Opaque key the PDF is stored under via IFileStorageService -- see FileEntity.BlobName.
    // Empty while Pending/Processing.
    public string BlobName { get; set; } = string.Empty;

    // The render/upload failure message, or null while Pending/Processing/Completed.
    public string ErrorMessage { get; set; }

    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
