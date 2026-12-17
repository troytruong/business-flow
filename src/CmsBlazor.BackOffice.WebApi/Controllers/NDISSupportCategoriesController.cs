using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCategories.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// NDIS Support Catalogue — SUPPORT_CATEGORY. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]
public class NDISSupportCategoriesController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISSupportCategoriesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetNDISSupportCategories([FromQuery] SearchCriteriaNDISSupportCategoryRequest request)
        => (await _mediator.Send(new GetNDISSupportCategoriesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetNDISSupportCategoryById(Guid id)
        => (await _mediator.Send(new GetNDISSupportCategoryByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateNDISSupportCategory([FromBody] CreateNDISSupportCategoryRequest request)
        => (await _mediator.Send(new CreateNDISSupportCategoryCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateNDISSupportCategory(Guid id, [FromBody] UpdateNDISSupportCategoryRequest request)
        => (await _mediator.Send(new UpdateNDISSupportCategoryCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteNDISSupportCategory(Guid id)
        => (await _mediator.Send(new DeleteNDISSupportCategoryCommand(id))).ToActionResult();
}
