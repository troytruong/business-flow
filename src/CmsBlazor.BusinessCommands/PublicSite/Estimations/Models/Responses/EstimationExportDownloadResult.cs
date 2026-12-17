namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;

// Deliberately NOT a BaseResponse<TItemResult,TResponse> -- a file download must return raw bytes
// with Content-Type/Content-Disposition headers, which the JSON-envelope pattern can't express.
// Mirrors CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.FileDownloadResult; kept as
// its own local type rather than reused across features, since Files is a BackOffice-scoped
// feature and this is PublicSite-scoped.
public sealed class EstimationExportDownloadResult
{
    public Stream Content { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}
