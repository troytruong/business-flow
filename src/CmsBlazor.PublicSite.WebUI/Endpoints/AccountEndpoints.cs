using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CmsBlazor.PublicSite.WebUI.Models;
using CmsBlazor.PublicSite.WebUI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CmsBlazor.PublicSite.WebUI.Endpoints;

// Plain (non-Blazor) form-post endpoints for login/register/logout. Deliberately NOT handled
// inside an interactive Razor component: signing a cookie in requires the real HttpContext of
// the initiating HTTP request, which an already-established Blazor Server circuit no longer has
// direct access to. This mirrors how the official ASP.NET Core Identity Blazor template itself
// structures Account/Login -- a static-rendered page posting to a minimal API endpoint.
public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/account/login", async (HttpContext http, ConsumerAuthApiClient authClient) =>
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

            // An admin-set temporary password forces a change before anything else -- see
            // ConsumerPasswordResetService/PublicSiteAuthController.ChangePassword. MainLayout
            // also guards every other page on the same claim, in case they navigate elsewhere
            // first instead of following this redirect.
            if (result.Token.MustChangePassword)
            {
                return Results.Redirect("/change-password");
            }

            return Results.Redirect(string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl);
        }).DisableAntiforgery();

        app.MapPost("/account/register", async (HttpContext http, ConsumerAuthApiClient authClient) =>
        {
            var form = await http.Request.ReadFormAsync();
            var email = form["email"].ToString();
            var password = form["password"].ToString();
            var fullName = form["fullName"].ToString();
            var role = form["role"].ToString();
            // Checkbox inputs are omitted from the posted form entirely when unchecked, rather than
            // posting "false" -- absence (empty string) means unchecked.
            var allowAdminContact = form["allowAdminContact"].ToString() == "true";
            var acceptPrivacyPolicy = form["acceptPrivacyPolicy"].ToString() == "true";
            // Set by Register.razor's own component state after its email-OTP step succeeds --
            // never typed in by the consumer. Register (Identity.WebApi) rejects the call outright
            // without a still-valid one for this exact email.
            var verificationToken = form["verificationToken"].ToString();

            var result = await authClient.RegisterAndLoginAsync(email, password, fullName, role, allowAdminContact, acceptPrivacyPolicy, verificationToken);
            if (!result.Success || result.Token is null)
            {
                return Results.Redirect($"/register?error=1&message={Uri.EscapeDataString(result.Error ?? "Registration failed.")}");
            }

            await SignInAsync(http, result.Token);
            return Results.Redirect("/");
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
            // "full_name" is TokenService.FullNameClaimType (PublicSite.Security) -- can't
            // reference that project directly (headless boundary), so the literal is duplicated
            // here. Kept as its own claim rather than folded into ClaimTypes.Name above, because
            // EstimateTool.razor scopes its shared-kiosk localStorage draft key off GetFullNameAsync
            // and needs that to stay the unique login identifier, not a display name two consumers
            // could share. Falls back to the login identifier for a token issued before this claim
            // existed.
            new(ConsumerClaimTypes.DisplayName, jwt.Claims.FirstOrDefault(c => c.Type == "full_name")?.Value
                ?? jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.UniqueName)?.Value
                ?? jwt.Subject),
            new(ConsumerClaimTypes.AccessToken, token.AccessToken),
            new(ConsumerClaimTypes.RefreshToken, token.RefreshToken),
            new(ConsumerClaimTypes.MustChangePassword, token.MustChangePassword ? "true" : "false")
        };

        // Carries the consumer's role (see BaseTokenService.BuildClaimsAsync, which emits one
        // ClaimTypes.Role claim per role onto the JWT itself) over into the cookie so
        // AuthorizeView/ClaimsPrincipal.IsInRole work in the WebUI the same way they gate actions
        // on the API.
        claims.AddRange(jwt.Claims.Where(c => c.Type == ClaimTypes.Role));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = token.ExpiresAt
        });
    }
}
