using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CmsBlazor.BackOffice.WebUI.Models;
using CmsBlazor.BackOffice.WebUI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CmsBlazor.BackOffice.WebUI.Endpoints;

// Plain (non-Blazor) form-post endpoints for login/logout. Deliberately NOT handled inside an
// interactive Razor component: signing a cookie in requires the real HttpContext of the
// initiating HTTP request, which an already-established Blazor Server circuit no longer has
// direct access to. No register endpoint here -- BackOffice has no self-registration by design;
// admin accounts are provisioned via the Users page (or the one-time bootstrap script for the
// very first admin).
public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/account/login", async (HttpContext http, AdminAuthApiClient authClient) =>
        {
            var form = await http.Request.ReadFormAsync();
            var email = form["email"].ToString();
            var password = form["password"].ToString();
            var returnUrl = form["returnUrl"].ToString();

            var result = await authClient.LoginAsync(email, password);
            if (!result.Success || result.Token is null)
            {
                return Results.Redirect($"/login?error=1&returnUrl={Uri.EscapeDataString(returnUrl)}");
            }

            await SignInAsync(http, result.Token);
            return Results.Redirect(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
        }).DisableAntiforgery();

        app.MapPost("/account/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login");
        }).DisableAntiforgery();
    }

    private static async Task SignInAsync(HttpContext http, AuthTokenDto token)
    {
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.AccessToken);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, jwt.Subject),
            new(ClaimTypes.Name, jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.UniqueName)?.Value ?? jwt.Subject),
            new(ClaimTypes.Email, jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value ?? string.Empty),
            new(AdminClaimTypes.AccessToken, token.AccessToken),
            new(AdminClaimTypes.RefreshToken, token.RefreshToken)
        };

        // Role claims come through with the standard WS-Federation URI type (see
        // BaseTokenService.BuildClaimsAsync) -- carry them across as real ClaimTypes.Role so
        // [Authorize(Roles = "Admin")] / AuthorizeView Roles="Admin" work against this principal.
        claims.AddRange(jwt.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => new Claim(ClaimTypes.Role, c.Value)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
        var principal = new ClaimsPrincipal(identity);

        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = token.ExpiresAt
        });
    }
}
