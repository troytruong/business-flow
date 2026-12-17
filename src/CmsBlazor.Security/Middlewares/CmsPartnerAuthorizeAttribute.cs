using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Security.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Security.Middlewares;

// Gates an endpoint behind partner (machine-to-machine) authentication.
// Requires a valid RS256 partner token AND that the partner both is entitled to,
// and explicitly requests (via the scope header), the endpoint's required scope.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class CmsPartnerAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string PartnerTokenHeader = "X-Partner-Token";
    public const string ScopeHeader = "X-Scope";

    private static readonly char[] ScopeSeparators = [' ', ','];

    private readonly string _requiredScope;

    public CmsPartnerAuthorizeAttribute(string requiredScope)
    {
        _requiredScope = requiredScope;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var tokenService = context.HttpContext.RequestServices.GetRequiredService<IPartnerTokenService>();

        var request = context.HttpContext.Request;

        var token = ExtractToken(request);
        if (string.IsNullOrWhiteSpace(token))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // Peek the (unverified) subject claim to know which partner's public key to
        // validate the signature against, then load that partner from the database.
        var partnerId = tokenService.GetUnvalidatedPartnerId(token);
        if (string.IsNullOrWhiteSpace(partnerId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var dbContext = context.HttpContext.RequestServices.GetRequiredService<BackOfficeIdentityDbContext>();
        var partner = await dbContext.Set<PartnerEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PartnerId == partnerId && p.IsActive);
        if (partner == null)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        TokenValidationResult tokenValidationResult;
        try
        {
            tokenValidationResult = await tokenService.ValidateAccessTokenAsync(token, partner);
        }
        catch (SecurityTokenException)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (!tokenValidationResult.IsValid)
        {
            context.Result = new UnauthorizedResult();
            return;
        }
        IDictionary<string, object> claims = tokenValidationResult.Claims;

        // Partner must be entitled to the scope (from the signed token).
        var allowedScopes = SplitScopes(claims.TryGetValue(PartnerTokenService.ScopeClaimType, out var scope) ? scope?.ToString() : null);
        if (!allowedScopes.Contains(_requiredScope, StringComparer.Ordinal))
        {
            context.Result = new ForbidResult();
            return;
        }

        // Client must explicitly request the scope via the scope header.
        var requestedScopes = SplitScopes(request.Headers[ScopeHeader].ToString());
        if (!requestedScopes.Contains(_requiredScope, StringComparer.Ordinal))
        {
            context.Result = new ForbidResult();
            return;
        }
    }

    private static string[] SplitScopes(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(ScopeSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string ExtractToken(HttpRequest request)
    {
        var header = request.Headers[PartnerTokenHeader].ToString();
        if (!string.IsNullOrWhiteSpace(header))
        {
            return header.Trim();
        }

        var authorization = request.Headers.Authorization.ToString();
        return authorization.StartsWith($"{JwtBearerDefaults.AuthenticationScheme} ", StringComparison.OrdinalIgnoreCase)
            ? authorization[$"{JwtBearerDefaults.AuthenticationScheme} ".Length..].Trim()
            : string.Empty;
    }
}
