using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs;

public sealed class FileItemResult : BaseItemResult<FileItemResult>
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeInBytes { get; set; }

    // Relative API path — GET this to retrieve the file's bytes.
    public string DownloadUrl { get; set; } = string.Empty;
}
