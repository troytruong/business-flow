using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Users.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Users.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.Core.Attributes.Validations;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] SearchCriteriaUserRequest request)
        => (await _mediator.Send(new GetUsersQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUserById(Guid id)
        => (await _mediator.Send(new GetUserByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        => (await _mediator.Send(new CreateUserCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request)
        => (await _mediator.Send(new UpdateUserCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id)
        => (await _mediator.Send(new DeleteUserCommand(id))).ToActionResult();

    [HttpPost("{id:guid}/roles")]
    public async Task<IActionResult> AssignRole(Guid id, [FromBody] AssignRoleRequest request)
        => (await _mediator.Send(new AssignRoleCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}/roles/{role}")]
    public async Task<IActionResult> RemoveRole(Guid id, [RequiredText] string role)
        => (await _mediator.Send(new RemoveRoleCommand(id, role))).ToActionResult();
}
