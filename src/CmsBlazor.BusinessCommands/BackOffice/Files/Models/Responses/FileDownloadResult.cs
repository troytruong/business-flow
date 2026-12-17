namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;

// Deliberately NOT a BaseResponse<TItemResult,TResponse> — every other feature's response is a
// JSON envelope via ToActionResult(), but a file download must return raw bytes with
// Content-Type/Content-Disposition headers, which the JSON-envelope pattern can't express.
// GetFileDownloadQueryHandler still goes through MediatR like every other handler; only the
// return shape differs. FilesController turns this into a FileStreamResult directly.
public sealed class FileDownloadResult
{
    public Stream Content { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}
