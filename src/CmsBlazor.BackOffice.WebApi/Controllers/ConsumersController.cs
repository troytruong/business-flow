using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class ConsumersController : ControllerBase
{
    private readonly IMediator _mediator;

    public ConsumersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetConsumers([FromQuery] SearchCriteriaConsumerRequest request)
        => (await _mediator.Send(new GetConsumersQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetConsumerById(Guid id)
        => (await _mediator.Send(new GetConsumerByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateConsumer([FromBody] CreateConsumerRequest request)
        => (await _mediator.Send(new CreateConsumerCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateConsumer(Guid id, [FromBody] UpdateConsumerRequest request)
        => (await _mediator.Send(new UpdateConsumerCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteConsumer(Guid id)
        => (await _mediator.Send(new DeleteConsumerCommand(id))).ToActionResult();

    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetConsumerPassword(Guid id, [FromBody] ResetConsumerPasswordRequest request)
        => (await _mediator.Send(new ResetConsumerPasswordCommand(id, request))).ToActionResult();

    [HttpPut("{id:guid}/role")]
    public async Task<IActionResult> SetConsumerRole(Guid id, [FromBody] SetConsumerRoleRequest request)
        => (await _mediator.Send(new SetConsumerRoleCommand(id, request))).ToActionResult();

    // Current status per consent type is already on GetConsumerById's own ConsumerItemResult.Consents
    // -- this is the full change-over-time log instead, merged across both consent types.
    [HttpGet("{id:guid}/consents/history")]
    public async Task<IActionResult> GetConsumerConsentHistory(Guid id, [FromQuery] SearchCriteriaConsumerConsentHistoryRequest request)
        => (await _mediator.Send(new GetConsumerConsentHistoryQuery(id, request))).ToActionResult();

    // The consumer's CURRENT total credit balance -- 200 with Balance 0 if they've never had a
    // transaction, 404 only if the consumer itself doesn't exist. See GetConsumerCreditQueryHandler.
    [HttpGet("{id:guid}/credits")]
    public async Task<IActionResult> GetConsumerCredit(Guid id)
        => (await _mediator.Send(new GetConsumerCreditQuery(id))).ToActionResult();

    // The full incoming/outgoing ledger -- mirrors GetConsumerConsentHistory's own shape.
    [HttpGet("{id:guid}/credits/history")]
    public async Task<IActionResult> GetConsumerCreditHistory(Guid id, [FromQuery] SearchCriteriaConsumerCreditHistoryRequest request)
        => (await _mediator.Send(new GetConsumerCreditHistoryQuery(id, request))).ToActionResult();
}
