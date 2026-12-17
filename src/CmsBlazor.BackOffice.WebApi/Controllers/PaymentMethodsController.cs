using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Payment methods of back-office admins and of consumers. Only an admin's own methods ever pay for
// anything (a deposit); a consumer's are kept as theirs but fund nothing, since consumers only spend
// credits on their own estimations.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class PaymentMethodsController : ControllerBase
{
    private readonly IMediator _mediator;

    public PaymentMethodsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // The calling admin's own methods -- what the BackOffice UI offers as "fund from my account".
    // The caller is resolved from their token, so this takes no id.
    [HttpGet("mine")]
    public async Task<IActionResult> GetMyPaymentMethods([FromQuery] SearchCriteriaPaymentMethodRequest request)
        => (await _mediator.Send(new GetMyPaymentMethodsQuery(request))).ToActionResult();

    [HttpGet("consumers/{consumerId:guid}")]
    public async Task<IActionResult> GetPaymentMethods(Guid consumerId, [FromQuery] SearchCriteriaPaymentMethodRequest request)
        => (await _mediator.Send(new GetPaymentMethodsQuery(consumerId, request))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreatePaymentMethod([FromBody] CreatePaymentMethodRequest request)
        => (await _mediator.Send(new CreatePaymentMethodCommand(request))).ToActionResult();

    // Soft delete -- settled payments keep pointing at this row, see PaymentMethodEntity.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeletePaymentMethod(Guid id)
        => (await _mediator.Send(new DeletePaymentMethodCommand(id))).ToActionResult();
}
