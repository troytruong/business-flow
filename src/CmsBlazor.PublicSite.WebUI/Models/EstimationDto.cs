namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.EstimationItemResult.
public sealed class EstimationDto
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public Guid ConsumerId { get; set; }
    public string ConsumerFullName { get; set; } = string.Empty;
    public string ConsumerEmail { get; set; } = string.Empty;
    public bool IsFavourite { get; set; }

    // The owner's custom label for this estimation -- null until they set one (Estimate Details
    // page only, see UpdateEstimationAliasNameCommand). Falls back to CreatedDate-only display
    // when null/empty.
    public string? AliasName { get; set; }

    // False when this estimation is merely assigned to the current consumer (view-only) rather
    // than owned by them -- the page hides favourite/delete/manage-assignees controls when false.
    public bool IsOwner { get; set; }

    public List<EstimationLineDto> Items { get; set; } = [];
    public List<EstimationSharedConsumerDto> SharedConsumers { get; set; } = [];

    public decimal Total => Items.Sum(i => i.Subtotal ?? 0m);
}

// Mirrors EstimationSharedConsumerItemResult.
public sealed class EstimationSharedConsumerDto
{
    public Guid Id { get; set; }
    public Guid? ConsumerId { get; set; }
    public string ConsumerFullName { get; set; } = string.Empty;
    public string ConsumerEmail { get; set; } = string.Empty;

    // True until the invited email registers -- see EstimationSharedConsumerEntity's comment.
    public bool IsPending { get; set; }

    // Last time the owner clicked "Invite" for this pending row -- null if they never have.
    public DateTime? InvitedDate { get; set; }
}

// Body for POST /api/estimation/v1/{id}/shared-consumers — mirrors ShareConsumerToEstimationRequest.
public sealed class ShareConsumerToEstimationRequestDto
{
    public string ConsumerEmail { get; set; } = string.Empty;
}

// Mirrors EstimationSupportItemPriceItemResult.
public sealed class EstimationLineDto
{
    public Guid Id { get; set; }
    public Guid LiveNDISSupportItemPriceId { get; set; }
    public Guid NDISSupportItemId { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public string Jurisdiction { get; set; } = string.Empty;
    public decimal? PriceLimit { get; set; }
    public decimal Quantity { get; set; }
    public decimal? Subtotal { get; set; }
}

// Body for POST /api/estimation/v1 — mirrors StoreEstimationSupportItemPriceRequest.
public sealed class StoreEstimationLineRequest
{
    public Guid LiveNDISSupportItemPriceId { get; set; }
    public decimal Quantity { get; set; }

    // Optional consumer-entered price overriding the catalogue's current price for this line.
    public decimal? PriceLimit { get; set; }
}

// Body for PUT /api/estimation/v1/{id}/favourite — mirrors UpdateEstimationFavouriteRequest.
public sealed class UpdateEstimationFavouriteRequest
{
    public bool IsFavourite { get; set; }
}

// Body for PUT /api/estimation/v1/{id}/alias — mirrors UpdateEstimationAliasNameRequest.
public sealed class UpdateEstimationAliasNameRequest
{
    public string AliasName { get; set; } = string.Empty;
}

// Mirrors EstimationExportItemResult -- metadata about the server-generated PDF artifact for one
// estimation. Its presence (GetEstimationExportAsync returning non-null) is what the UI uses to
// decide whether to show an "Export PDF" button, a "Generating..." state, a "Download PDF" link,
// or a failure message -- see Status. Generation itself happens in a Hangfire background job
// (EstimationExportProcessor), not inline in the export request, so a freshly-created export
// starts out Pending/Processing rather than immediately downloadable.
public sealed class EstimationExportDto
{
    public Guid Id { get; set; }
    public Guid EstimationId { get; set; }

    // "Pending" | "Processing" | "Completed" | "Failed" -- mirrors EstimationExportStatus,
    // serialized as its member name (JsonStringEnumConverter on the backend enum).
    public string Status { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }
    public string? ErrorMessage { get; set; }
}
