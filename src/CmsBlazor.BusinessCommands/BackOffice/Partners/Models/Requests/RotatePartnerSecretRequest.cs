using CmsBlazor.Core.Attributes.Validations;
namespace CmsBlazor.BusinessCommands.BackOffice.Partners.Models.Requests;

public class RotatePartnerSecretRequest
{
    // New plaintext secret; generates a fresh RSA keypair and PartnerSignature, immediately
    // invalidating the previous PartnerSignature.
    [RequiredText]
    public string PartnerSecret { get; set; } = string.Empty;
}
