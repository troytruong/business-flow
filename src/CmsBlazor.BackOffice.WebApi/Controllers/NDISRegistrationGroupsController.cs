using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// NDIS Support Catalogue — REGISTRATION_GROUP. See NDIS-Support-Catalogue-2024-25-ER-diagram.mmd.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]
public class NDISRegistrationGroupsController : ControllerBase
{
    private readonly IMediator _mediator;

    public NDISRegistrationGroupsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetNDISRegistrationGroups([FromQuery] SearchCriteriaNDISRegistrationGroupRequest request)
        => (await _mediator.Send(new GetNDISRegistrationGroupsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetNDISRegistrationGroupById(Guid id)
        => (await _mediator.Send(new GetNDISRegistrationGroupByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateNDISRegistrationGroup([FromBody] CreateNDISRegistrationGroupRequest request)
        => (await _mediator.Send(new CreateNDISRegistrationGroupCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateNDISRegistrationGroup(Guid id, [FromBody] UpdateNDISRegistrationGroupRequest request)
        => (await _mediator.Send(new UpdateNDISRegistrationGroupCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteNDISRegistrationGroup(Guid id)
        => (await _mediator.Send(new DeleteNDISRegistrationGroupCommand(id))).ToActionResult();
}
