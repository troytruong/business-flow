using CmsBlazor.BackOffice.Security.Enums;
using CmsBlazor.BackOffice.Security.Middlewares;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CmsBlazor.BackOffice.WebApi.Controllers;

// Partner (machine-to-machine) lifecycle administration — CRUD, credential rotation, and
// activation/deactivation. Distinct from CmsBlazor.Identity.WebApi's PartnerAuthController,
// which stays anonymous and only exchanges a partner's existing credentials for an access
// token (POST /api/partner/token). All actions here require BackOffice Admin, and are
// addressed by the external PartnerId (not the internal Guid Id) throughout.
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]
public class PartnersController : ControllerBase
{
    private readonly IMediator _mediator;

    public PartnersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetPartners([FromQuery] SearchCriteriaPartnerRequest request)
        => (await _mediator.Send(new GetPartnersQuery(request))).ToActionResult();

    [HttpGet("{partnerId}")]
    public async Task<IActionResult> GetPartnerByPartnerId(string partnerId)
        => (await _mediator.Send(new GetPartnerByPartnerIdQuery(partnerId))).ToActionResult();

    // Provisions a new partner: generates its RSA keypair via GeneratePartnerKeyPair and
    // returns the credential (PartnerSignature) and PublicKeyPem the partner must store —
    // neither can be retrieved again after this call.
    [HttpPost]
    public async Task<IActionResult> CreatePartner([FromBody] CreatePartnerRequest request)
        => (await _mediator.Send(new CreatePartnerCommand(request))).ToActionResult();

    // Updates display/authorization metadata (Name, Scopes) only. Credentials and
    // activation status are managed by the dedicated actions below.
    [HttpPut("{partnerId}")]
    public async Task<IActionResult> UpdatePartner(string partnerId, [FromBody] UpdatePartnerRequest request)
        => (await _mediator.Send(new UpdatePartnerCommand(partnerId, request))).ToActionResult();

    // Soft-deletes a partner (ISoftDeletable) — once deleted it drops out of every query
    // (global soft-delete filter), including IssueToken's lookup, so it can no longer
    // authenticate. Prefer status deactivation for a reversible block; use delete for
    // permanent removal.
    [HttpDelete("{partnerId}")]
    public async Task<IActionResult> DeletePartner(string partnerId)
        => (await _mediator.Send(new DeletePartnerCommand(partnerId))).ToActionResult();

    // Rotates a partner's keypair and credential: generates a fresh RSA keypair and
    // PartnerSignature, immediately invalidating the previous PartnerSignature (it can no
    // longer verify against the new PublicKeyPem, nor match the new stored value). Use this
    // to recover from a suspected leak of a partner's credential without waiting for expiry —
    // PartnerSignature has none.
    [HttpPost("{partnerId}/rotate")]
    public async Task<IActionResult> RotatePartnerSecret(string partnerId, [FromBody] RotatePartnerSecretRequest request)
        => (await _mediator.Send(new RotatePartnerSecretCommand(partnerId, request))).ToActionResult();

    // Activates or deactivates a partner. Deactivation is immediate and total: IssueToken's
    // lookup filters on IsActive, and CmsPartnerAuthorizeAttribute reloads the partner and
    // re-checks IsActive on every request, so it also invalidates any already-issued access
    // tokens for this partner (not just future /token calls).
    [HttpPost("{partnerId}/status")]
    public async Task<IActionResult> SetPartnerStatus(string partnerId, [FromBody] SetPartnerStatusRequest request)
        => (await _mediator.Send(new SetPartnerStatusCommand(partnerId, request))).ToActionResult();
}
