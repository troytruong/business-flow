using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.Database.BackOfficeIdentity.Entities;

public class PartnerEntity : BaseEntity, ISoftDeletable, IAuditable
{
    // Unique public identifier for the partner (issued at provisioning).
    public string PartnerId { get; set; } = string.Empty;

    // The partner's credential: a base64 RSA-SHA256 signature (PKCS#1 v1.5) over
    // "{PartnerId}:{SecretHash}", produced at provisioning with the partner's private key.
    // Unique. The partner presents it in the request body; verification compares it against
    // this stored value (constant-time) AND RSA-verifies it against PublicKeyPem.
    public string PartnerSignature { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    // Space-delimited list of scopes this partner is allowed to request.
    public string Scopes { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    // SPKI PEM public key. Used server-side to validate the RS256 access tokens issued to
    // this partner (ValidateAccessTokenAsync), matched against the public key the partner
    // presents in the X-Partner-Public-Key header, and used to RSA-verify PartnerSignature.
    public string PublicKeyPem { get; set; } = string.Empty;

    // SHA256 (base64) of the partner's secret. Server-side only: it is the second component
    // of the RSA-signed payload "{PartnerId}:{SecretHash}", and the passphrase that decrypts
    // EncryptedPrivateKeyPem. Never sent by the partner.
    public string SecretHash { get; set; } = string.Empty;

    // PKCS#8 PEM private key encrypted with SecretHash as the PEM passphrase.
    // Decrypted server-side (GenerateAccessToken) to sign this partner's access tokens after
    // credentials are verified.
    public string EncryptedPrivateKeyPem { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
