namespace CmsBlazor.BackOffice.WebUI.Services;

// Custom claim types stashed on the cookie's ClaimsPrincipal at sign-in so later requests can
// attach the admin's own CmsBlazor JWT as a Bearer token without a second round trip to
// Identity.WebApi. Standard claims (NameIdentifier/Email/Name/Role) hold the values decoded from
// that JWT for display/authorization; this one holds the raw token itself.
public static class AdminClaimTypes
{
    public const string AccessToken = "cms_access_token";
    public const string RefreshToken = "cms_refresh_token";
}
