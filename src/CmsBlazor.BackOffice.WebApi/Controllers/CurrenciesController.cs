using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Products.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Products.Models.Requests;
using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// The currencies product types are paid in: the one internal currency (CREDIT, seeded) and real
// ones (AUD, USD). Admin-only. Nothing converts between them.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class CurrenciesController : ControllerBase
{
    private readonly IMediator _mediator;

    public CurrenciesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetCurrencies([FromQuery] SearchCriteriaCurrencyRequest request)
        => (await _mediator.Send(new GetCurrenciesQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCurrencyById(Guid id)
        => (await _mediator.Send(new GetCurrencyByIdQuery(id))).ToActionResult();

    [HttpPost]
    public async Task<IActionResult> CreateCurrency([FromBody] CreateCurrencyRequest request)
        => (await _mediator.Send(new CreateCurrencyCommand(request))).ToActionResult();

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCurrency(Guid id, [FromBody] UpdateCurrencyRequest request)
        => (await _mediator.Send(new UpdateCurrencyCommand(id, request))).ToActionResult();
}
