using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Identity.WebApi.Models;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.Identity.WebApi.Controllers;

// Partner lifecycle administration (create/rotate/deactivate) lives in
// CmsBlazor.BackOffice.WebApi's PartnersController, gated by
// [CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]. This controller only exchanges an
// already-provisioned partner's credentials for an access token.
[ApiController]
[Route("api/partner")]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public class PartnerAuthController : ControllerBase
{
    private readonly BackOfficeIdentityDbContext _dbContext;
    private readonly IPartnerTokenService _partnerTokenService;

    public PartnerAuthController(
        BackOfficeIdentityDbContext dbContext,
        IPartnerTokenService partnerTokenService)
    {
        _dbContext = dbContext;
        _partnerTokenService = partnerTokenService;
    }

    // Header carrying the partner's SPKI PEM public key.
    public const string PartnerPublicKeyHeader = "X-Partner-Public-Key";

    // Client-credentials grant. The provider issues PartnerId + PartnerSignature to the partner
    // at provisioning; the partner sends them in the body and its public key in the
    // X-Partner-Public-Key header on every call. The server looks up the partner by PartnerId,
    // verifies PartnerSignature (constant-time compare against the stored value AND RSA
    // verification against the partner's public key) and the header public key against the
    // stored public key, then signs an RS256 access token with the partner's private key.
    [HttpPost("token")]
    public async Task<IActionResult> IssueToken([FromBody] PartnerTokenRequest request)
    {
        var publicKeyPem = Request.Headers[PartnerPublicKeyHeader].ToString();

        if (string.IsNullOrWhiteSpace(request.PartnerId)
            || string.IsNullOrWhiteSpace(request.PartnerSignature)
            || string.IsNullOrWhiteSpace(publicKeyPem))
        {
            return Unauthorized("Invalid client credentials.");
        }

        var partner = await _dbContext.Set<PartnerEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PartnerId == request.PartnerId && p.IsActive);

        if (partner == null)
        {
            return Unauthorized("Invalid client credentials.");
        }

        if (!_partnerTokenService.VerifyPartnerCredentials(partner, request.PartnerSignature, publicKeyPem))
        {
            return Unauthorized("Invalid client credentials.");
        }

        var accessToken = _partnerTokenService.GenerateAccessToken(partner, out var expiresAt);

        return Ok(new PartnerTokenResponse
        {
            AccessToken = accessToken,
            Scope = partner.Scopes,
            ExpiresAt = expiresAt
        });
    }
}
