using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Requests;
using CmsBlazor.Core.Attributes.Validations;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// Upload a CSV/XLSX NDIS Support Catalogue file ("Current Support Items" layout — see
// NDIS-Support-Catalogue-2024-25-ER-diagram.mmd) and process it into NDISSupportCategory/
// NDISRegistrationGroup/NDISSupportItem/NDISSupportItemPrice via a Hangfire background job. Upload only
// stores the file and enqueues the job; poll GET .../{id} for progress/outcome.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]
public class NDISSupportCatalogueImportsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportCatalogueImportsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetNDISSupportCatalogueImports([FromQuery] SearchCriteriaNDISSupportCatalogueImportRequest request)
        => (await _mediator.Send(new GetNDISSupportCatalogueImportsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetNDISSupportCatalogueImportById(Guid id)
        => (await _mediator.Send(new GetNDISSupportCatalogueImportByIdQuery(id))).ToActionResult();

    [HttpPost]
    // A full NDIS Support Catalogue workbook (~4,000 price rows) comfortably fits under 25 MB.
    public async Task<IActionResult> UploadNDISSupportCatalogueImport([UploadedFile(25 * 1024 * 1024, ".csv", ".xlsx")] IFormFile file)
        => (await _mediator.Send(new UploadNDISSupportCatalogueImportCommand(file))).ToActionResult();
}
