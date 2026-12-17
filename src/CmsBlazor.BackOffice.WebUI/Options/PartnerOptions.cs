namespace CmsBlazor.BackOffice.WebUI.Options;

// This app is the "partner" fronting Identity.WebApi's backoffice.auth.login action on behalf of
// browser users -- an admin's browser can never hold these credentials directly (see
// CmsPartnerAuthorizeAttribute / PartnerTokenService), so every login call goes through this
// server-side partner identity first. Seed with the generate-partner-sql skill.
public sealed class PartnerOptions
{
    public string PartnerId { get; set; } = string.Empty;
    public string PartnerSignature { get; set; } = string.Empty;
    public string PublicKeyPem { get; set; } = string.Empty;
}
