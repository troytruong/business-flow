using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;

public class CreatePartnerRequest
{
    [RequiredText]
    public string PartnerId { get; set; } = string.Empty;

    // Plaintext secret, used once to derive SecretHash and the private-key passphrase.
    // Never stored — only SecretHash (server-side) is persisted.
    [RequiredText]
    public string PartnerSecret { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    // Space-delimited list of scopes this partner is allowed to request.
    public string Scopes { get; set; } = string.Empty;
}
