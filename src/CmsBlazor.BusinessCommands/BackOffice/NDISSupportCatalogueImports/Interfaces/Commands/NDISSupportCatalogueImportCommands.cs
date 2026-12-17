using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Commands;

public record UploadNDISSupportCatalogueImportCommand(IFormFile File) : IRequest<NDISSupportCatalogueImportResponse>;
