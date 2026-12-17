using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Queries;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Requests;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.PublicSite.Security.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.PublicSite.WebApi.Controllers;

// Stores a consumer's whole batch of selected NDIS NDISSupportItemPrices as one Estimation.
[ApiController]
[Route("api/[controller]/v1")]
[CmsPublicSiteAuthorize]
public class EstimationController : ControllerBase
{
    private readonly IMediator _mediator;

    public EstimationController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyEstimations([FromQuery] SearchCriteriaEstimationRequest request)
        => (await _mediator.Send(new GetMyEstimationsQuery(request))).ToActionResult();

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetEstimationById(Guid id)
        => (await _mediator.Send(new GetEstimationByIdQuery(id))).ToActionResult();

    // Any authenticated consumer may own/create any number of estimations, and manage sharing on
    // the ones they own via ShareConsumer/RemoveSharedConsumer below.
    [HttpPost]
    public async Task<IActionResult> StoreEstimation(
        [FromBody, NotEmptyList("At least one selected support item price is required.")] List<StoreEstimationSupportItemPriceRequest> request)
        => (await _mediator.Send(new StoreEstimationCommand(request))).ToActionResult();

    [HttpPut("{id:guid}/favourite")]
    public async Task<IActionResult> UpdateFavourite(Guid id, [FromBody] UpdateEstimationFavouriteRequest request)
        => (await _mediator.Send(new UpdateEstimationFavouriteCommand(id, request))).ToActionResult();

    // Owner-only rename.
    [HttpPut("{id:guid}/alias")]
    public async Task<IActionResult> UpdateAliasName(Guid id, [FromBody] UpdateEstimationAliasNameRequest request)
        => (await _mediator.Send(new UpdateEstimationAliasNameCommand(id, request))).ToActionResult();

    [HttpPost("{id:guid}/export")]
    public async Task<IActionResult> ExportEstimation(Guid id)
        => (await _mediator.Send(new ExportEstimationCommand(id))).ToActionResult();

    [HttpGet("{id:guid}/export")]
    public async Task<IActionResult> GetEstimationExport(Guid id)
        => (await _mediator.Send(new GetEstimationExportQuery(id))).ToActionResult();

    // Owner-only. Separate, explicit, repeatable action from the get-or-create ExportEstimation
    // above -- resets an existing export back to Pending and re-enqueues it.
    [HttpPost("{id:guid}/export/regenerate")]
    public async Task<IActionResult> RegenerateEstimationExport(Guid id)
        => (await _mediator.Send(new RegenerateEstimationExportCommand(id))).ToActionResult();

    [HttpGet("{id:guid}/export/download")]
    public async Task<IActionResult> DownloadEstimationExport(Guid id)
    {
        var result = await _mediator.Send(new GetEstimationExportDownloadQuery(id));
        if (result == null)
        {
            return NotFound();
        }

        return File(result.Content, result.ContentType, result.FileName);
    }

    // Only the estimation's owner manages who's assigned to it.
    [HttpPost("{id:guid}/shared-consumers")]
    public async Task<IActionResult> ShareConsumer(Guid id, [FromBody] ShareConsumerToEstimationRequest request)
        => (await _mediator.Send(new ShareConsumerToEstimationCommand(id, request))).ToActionResult();

    [HttpDelete("{id:guid}/shared-consumers/{sharedConsumerId:guid}")]
    public async Task<IActionResult> RemoveSharedConsumer(Guid id, Guid sharedConsumerId)
        => (await _mediator.Send(new RemoveSharedConsumerFromEstimationCommand(id, sharedConsumerId))).ToActionResult();

    // Explicit, repeatable send/resend -- ShareConsumer above no longer emails anything by itself.
    [HttpPost("{id:guid}/shared-consumers/{sharedConsumerId:guid}/invite")]
    public async Task<IActionResult> InviteSharedConsumer(Guid id, Guid sharedConsumerId)
        => (await _mediator.Send(new InviteSharedConsumerCommand(id, sharedConsumerId))).ToActionResult();

    // The one deliberately anonymous action on this controller -- the invited person may have no
    // account to authenticate with. AllowAnonymous on an action safely overrides the class-level
    // CmsPublicSiteAuthorize for just this endpoint (BaseCmsAuthorizeAttribute checks for it
    // explicitly) without touching any other action's authorization, unlike a class-level
    // AllowAnonymous would -- see CLAUDE.md's rule against class-level AllowAnonymous (and the
    // identity-auth skill) for why that distinction matters.
    [HttpPost("shared-consumers/decline")]
    [AllowAnonymous]
    public async Task<IActionResult> DeclineEstimationSharing([FromQuery, RequiredText(ErrorMessage = "This invite link is invalid.")] string token)
        => (await _mediator.Send(new DeclineEstimationSharingCommand(token))).ToActionResult();
}
