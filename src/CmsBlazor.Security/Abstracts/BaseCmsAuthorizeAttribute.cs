using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CmsBlazor.Security.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CmsBlazor.Security.Middlewares;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public abstract class BaseCmsAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string[] _allowedRoles;

    protected BaseCmsAuthorizeAttribute(params string[] allowedRoles)
    {
        _allowedRoles = allowedRoles ?? [];
    }

    // Resolved from request services because attributes cannot receive constructor-injected services.
    protected abstract BaseJwtOptions GetJwtOptions(IServiceProvider serviceProvider);

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (AllowsAnonymous(context))
        {
            return Task.CompletedTask;
        }

        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return Task.CompletedTask;
        }

        var jwtOptions = GetJwtOptions(context.HttpContext.RequestServices);
        if (!HasExpectedIssuerAndAudience(user, jwtOptions))
        {
            context.Result = new UnauthorizedResult();
            return Task.CompletedTask;
        }

        if (_allowedRoles.Length > 0 && !_allowedRoles.Any(user.IsInRole))
        {
            context.Result = new ForbidResult();
        }

        return Task.CompletedTask;
    }

    private static bool AllowsAnonymous(AuthorizationFilterContext context)
    {
        return context.Filters.Any(filter => filter is IAllowAnonymousFilter)
            || context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
    }

    private static bool HasExpectedIssuerAndAudience(ClaimsPrincipal user, BaseJwtOptions options)
    {
        var hasIssuer = user.FindAll(JwtRegisteredClaimNames.Iss)
            .Any(claim => string.Equals(claim.Value, options.Issuer, StringComparison.Ordinal));

        var hasAudience = user.FindAll(JwtRegisteredClaimNames.Aud)
            .Any(claim => string.Equals(claim.Value, options.Audience, StringComparison.Ordinal));

        return hasIssuer && hasAudience;
    }
}