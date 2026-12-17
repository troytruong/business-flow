using System.ComponentModel.DataAnnotations;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.HangFireJobs.Interfaces.Queries;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Integration.HangFireProvider.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.WebApi.BackOffice.Controllers;

// Management endpoints for jobs Hangfire persists in the cms_blazor database (Database.Cms) —
// separate from the Hangfire dashboard (/hangfire), which stays available for visual inspection.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class HangFireController : ControllerBase
{
    private readonly IMediator _mediator;

    public HangFireController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
        => (await _mediator.Send(new GetHangFireOverviewQuery())).ToActionResult();

    [HttpGet("recurring-jobs")]
    public async Task<IActionResult> GetRecurringJobs()
        => (await _mediator.Send(new GetRecurringJobsQuery())).ToActionResult();

    [HttpPost("recurring-jobs/{id}/trigger")]
    public async Task<IActionResult> TriggerRecurringJob([RequiredText] string id)
        => (await _mediator.Send(new TriggerRecurringJobCommand(id))).ToActionResult();

    [HttpDelete("recurring-jobs/{id}")]
    public async Task<IActionResult> RemoveRecurringJob([RequiredText] string id)
        => (await _mediator.Send(new RemoveRecurringJobCommand(id))).ToActionResult();

    // Job ids are Hangfire-assigned strings (not Guids), unlike every other {id:guid} route in this API.
    [HttpGet("jobs")]
    public async Task<IActionResult> GetJobs(
        [FromQuery] HangFireJobState state,
        [FromQuery, Range(0, int.MaxValue, ErrorMessage = GetHangFireJobsQuery.PagingMessage)] int from = 0,
        [FromQuery, Range(1, GetHangFireJobsQuery.MaxCount, ErrorMessage = GetHangFireJobsQuery.PagingMessage)] int count = 20)
        => (await _mediator.Send(new GetHangFireJobsQuery(state, from, count))).ToActionResult();

    [HttpPost("jobs/{id}/requeue")]
    public async Task<IActionResult> RequeueJob([RequiredText] string id)
        => (await _mediator.Send(new RequeueJobCommand(id))).ToActionResult();

    [HttpDelete("jobs/{id}")]
    public async Task<IActionResult> DeleteJob([RequiredText] string id)
        => (await _mediator.Send(new DeleteJobCommand(id))).ToActionResult();
}
