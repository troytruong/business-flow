using CmsBlazor.Core.Abstracts;

namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Responses.DTOs;

// Used by List/Get/Update/Status/Delete. Deliberately excludes PartnerSignature — it's a bearer
// credential, not a display field; only PartnerCredentialItemResult (Create/Rotate, a one-time
// reveal) carries it. Mirrors UserItemResult excluding PasswordHash.
public sealed class PartnerItemResult : BaseItemResult<PartnerItemResult>
{
    public string PartnerId { get; set; } = string.Empty;
    public string PublicKeyPem { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Scopes { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
