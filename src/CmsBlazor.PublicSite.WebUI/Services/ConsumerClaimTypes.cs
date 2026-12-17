namespace CmsBlazor.PublicSite.WebUI.Services;

// Custom claim types stashed on the cookie's ClaimsPrincipal at sign-in so later requests can
// attach the consumer's own CmsBlazor JWT as a Bearer token without a second round trip to
// Identity.WebApi. Standard claims (NameIdentifier/Email/Name) hold the values decoded from that
// JWT for display; these hold the raw tokens themselves (plus DisplayName, see below).
public static class ConsumerClaimTypes
{
    public const string AccessToken = "cms_access_token";
    public const string RefreshToken = "cms_refresh_token";

    // "true"/"false" string, stamped from AuthTokenDto.MustChangePassword at sign-in. MainLayout
    // checks this on every page load to force a redirect to /change-password -- see
    // AccountEndpoints.SignInAsync and MainLayout.razor.
    public const string MustChangePassword = "cms_must_change_password";

    // The consumer's real full name (ConsumerIdentityEntity.FullName), for display only (header
    // greeting, /profile). Deliberately NOT folded into the standard ClaimTypes.Name claim above --
    // that one stays the unique login identifier because EstimateTool.razor scopes a shared-kiosk
    // localStorage key off it (CurrentConsumerAccessor.GetFullNameAsync), and two consumers could
    // share a display name.
    public const string DisplayName = "cms_display_name";
}
