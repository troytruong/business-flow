using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Files.Validations;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// File upload/download and metadata management. Bytes live in Azure Blob Storage
// (IFileStorageService); only metadata (name, content type, size, blob key) is in Postgres.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor, BackOfficeRoles.Author)]
public class FilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public FilesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetFiles([FromQuery] SearchCriteriaFileRequest request)
        => (await _mediator.Send(new GetFilesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetFileById(Guid id)
        => (await _mediator.Send(new GetFileByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> UploadFile([StoredFile] IFormFile file)
        => (await _mediator.Send(new UploadFileCommand(file))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteFile(Guid id)
        => (await _mediator.Send(new DeleteFileCommand(id))).ToActionResult();

    // Not a JSON envelope — see FileDownloadResult. 404s if the metadata row doesn't exist
    // (soft-deleted or never existed) or if the row exists but its blob is missing.
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> DownloadFile(Guid id)
    {
        var result = await _mediator.Send(new GetFileDownloadQuery(id));
        if (result == null)
        {
            return NotFound();
        }

        return File(result.Content, result.ContentType, result.FileName);
    }
}
