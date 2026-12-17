namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.Options;

public sealed class EstimationSharingOptions
{
    // Where ShareConsumerToEstimationCommandHandler points an invited-but-unregistered email's
    // "create an account" link -- same shape as PasswordResetOptions.PublicSiteWebUiBaseUrl, but
    // configured separately since PublicSite.WebApi (where this handler runs) never registers
    // PublicSite.Security's PasswordResetOptions (that's Identity.WebApi's, for the forgot-password
    // flow only).
    public string PublicSiteWebUiBaseUrl { get; set; } = string.Empty;
}
