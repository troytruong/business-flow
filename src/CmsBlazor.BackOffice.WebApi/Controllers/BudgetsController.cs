using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.Database.Cms.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Budgets: every back-office account owns one -- money in the real currencies its owner adds to it, a
// balance per currency -- and only its owner deposits into it. The "mine" actions are the owner's self-service,
// open to EVERY signed-in back-office account whatever its role (the class-level attribute has no
// roles); reading somebody else's budget is Admin-only. Completing or cancelling a deposit is an
// admin's call, on TransactionsController.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize]
public class BudgetsController : ControllerBase
{
    private readonly IMediator _mediator;

    public BudgetsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMyBudget()
        => (await _mediator.Send(new GetBudgetQuery(null))).ToActionResult();

    // Adds any active real currency to the caller's budget, or restores one they removed.
    [HttpPost("mine/currencies")]
    public async Task<IActionResult> AddMyBudgetCurrency([FromBody] AddBudgetCurrencyRequest request)
        => (await _mediator.Send(new AddBudgetCurrencyCommand(request))).ToActionResult();

    // Only while that balance is empty; its history stays.
    [HttpDelete("mine/currencies/{currencyCode}")]
    public async Task<IActionResult> RemoveMyBudgetCurrency(string currencyCode)
        => (await _mediator.Send(new RemoveBudgetCurrencyCommand(currencyCode))).ToActionResult();

    [HttpGet("mine/history")]
    public async Task<IActionResult> GetMyBudgetHistory([FromQuery] SearchCriteriaBudgetHistoryRequest request)
        => (await _mediator.Send(new GetBudgetHistoryQuery(null, request))).ToActionResult();

    // Pending ones included: a deposit counts once an admin completes it.
    [HttpGet("mine/deposits")]
    public async Task<IActionResult> GetMyBudgetDeposits([FromQuery] SearchCriteriaBudgetDepositRequest request)
        => (await _mediator.Send(new GetMyBudgetDepositsQuery(request))).ToActionResult();

    [HttpPost("mine/deposits")]
    public async Task<IActionResult> CreateBudgetDeposit([FromBody] CreateBudgetDepositRequest request)
        => (await _mediator.Send(new CreateBudgetDepositCommand(request))).ToActionResult();

    [HttpGet("mine/payment-methods")]
    public async Task<IActionResult> GetMyPaymentMethods([FromQuery] SearchCriteriaPaymentMethodRequest request)
        => (await _mediator.Send(new GetMyPaymentMethodsQuery(request))).ToActionResult();

    // Always the caller's own -- the same command as PaymentMethodsController's, pinned to them.
    [HttpPost("mine/payment-methods")]
    public async Task<IActionResult> CreateMyPaymentMethod([FromBody] CreateBudgetPaymentMethodRequest request)
        => (await _mediator.Send(new CreatePaymentMethodCommand(new CreatePaymentMethodRequest
        {
            OwnerType = PartyType.BackOfficeUser,
            PaymentType = request.PaymentType,
            DisplayName = request.DisplayName
        }))).ToActionResult();

    [HttpDelete("mine/payment-methods/{id:guid}")]
    public async Task<IActionResult> DeleteMyPaymentMethod(Guid id)
        => (await _mediator.Send(new DeleteMyPaymentMethodCommand(id))).ToActionResult();

    // What a budget can hold -- every active real currency -- for any account to pick from.
    [HttpGet("currencies")]
    public async Task<IActionResult> GetBudgetCurrencies([FromQuery] SearchCriteriaCurrencyRequest request)
        => (await _mediator.Send(new GetBudgetCurrenciesQuery(request))).ToActionResult();

    // "mine" and "currencies" can't collide with these: it never satisfies the guid constraint.
    [HttpGet("{ownerId:guid}")]
    [CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
    public async Task<IActionResult> GetBudget(Guid ownerId)
        => (await _mediator.Send(new GetBudgetQuery(ownerId))).ToActionResult();

    [HttpGet("{ownerId:guid}/history")]
    [CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
    public async Task<IActionResult> GetBudgetHistory(Guid ownerId, [FromQuery] SearchCriteriaBudgetHistoryRequest request)
        => (await _mediator.Send(new GetBudgetHistoryQuery(ownerId, request))).ToActionResult();
}
