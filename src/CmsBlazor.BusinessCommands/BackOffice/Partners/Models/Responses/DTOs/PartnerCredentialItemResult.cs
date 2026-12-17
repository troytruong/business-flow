using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs;

// Used only by Create/Rotate — the one-time reveal of a partner's credential. Never returned by
// List/Get/Update/Status/Delete (see PartnerItemResult).
public sealed class PartnerCredentialItemResult : BaseItemResult<PartnerCredentialItemResult>
{
    public string PartnerId { get; set; } = string.Empty;

    // Returned only here — store it securely; it cannot be retrieved again.
    public string PartnerSignature { get; set; } = string.Empty;

    public string PublicKeyPem { get; set; } = string.Empty;
}
