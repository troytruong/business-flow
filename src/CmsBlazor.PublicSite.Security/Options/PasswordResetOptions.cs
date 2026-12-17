namespace CmsBlazor.PublicSite.Security.Options;

public sealed class PasswordResetOptions
{
    // The externally-reachable base URL of PublicSite.WebUI (e.g. "http://localhost:5063") --
    // this is what the reset-password EMAIL LINK points at, so it must be reachable from the
    // consumer's own browser/mail client, never an internal Docker service name.
    public string PublicSiteWebUiBaseUrl { get; set; } = string.Empty;
}
