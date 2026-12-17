using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Commands;

public record UploadFileCommand(IFormFile File) : IRequest<FileResponse>;

public record DeleteFileCommand(Guid Id) : IRequest<FileResponse>;
