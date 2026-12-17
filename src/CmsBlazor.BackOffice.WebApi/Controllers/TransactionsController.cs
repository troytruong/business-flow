using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Value moving between two accounts -- consumers or back-office admins. Admin-only: every action here either moves money or
// reads somebody's financial history.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class TransactionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TransactionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // partyId is optional and matches EITHER side of the transaction -- see GetTransactionsQuery.
    // It may name a consumer or a back-office admin.
    [HttpGet]
    public async Task<IActionResult> GetTransactions([FromQuery] SearchCriteriaTransactionRequest request)
        => (await _mediator.Send(new GetTransactionsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTransactionById(Guid id)
        => (await _mediator.Send(new GetTransactionByIdQuery(id))).ToActionResult();

    // Sells credits to a consumer, paid out of the calling admin's own budget at the credit variant's
    // price, in its currency. Creates the transaction Pending and holds that price on the budget;
    // nothing moves until it is completed below. A budget is only ever deposited into by its owner
    // (BudgetsController), so there is no admin-to-admin top-up here.
    [HttpPost("deposit")]
    public async Task<IActionResult> CreateDeposit([FromBody] CreateDepositRequest request)
        => (await _mediator.Send(new CreateDepositCommand(request))).ToActionResult();

    // Pending -> Processing | Completed | Cancelled, Processing -> Completed | Cancelled. Completing
    // pays the recipient out of the payer's held funds; cancelling gives the hold back.
    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateTransactionStatus(Guid id, [FromBody] UpdateTransactionStatusRequest request)
        => (await _mediator.Send(new UpdateTransactionStatusCommand(id, request))).ToActionResult();
}
