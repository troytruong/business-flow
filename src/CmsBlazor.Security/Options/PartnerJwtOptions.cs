namespace CmsBlazor.Security.Options;

// Asymmetric (RS256) JWT configuration for partner / machine-to-machine tokens.
// Tokens are signed and validated with each partner's own RSA keypair
// (PartnerEntity.EncryptedPrivateKeyPem / PublicKeyPem), not a shared server key.
public sealed class PartnerJwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; set; } = 60;

    // Server-held secret (config/env — never stored in the Partners table) used to derive the
    // PEM passphrase that protects each partner's EncryptedPrivateKeyPem. Without it, reading
    // the Partners table alone (which holds SecretHash) is no longer sufficient to decrypt a
    // partner's private key. Rotate by re-wrapping every partner's EncryptedPrivateKeyPem.
    public string PrivateKeyPepper { get; set; } = string.Empty;
}
