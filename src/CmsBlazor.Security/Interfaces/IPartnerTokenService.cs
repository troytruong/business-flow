using CmsBlazor.Database.BackOfficeIdentity.Entities;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Security.Interfaces;

public interface IPartnerTokenService
{
    // Issues an RS256 JWT for the partner, signed with the partner's own private key
    // (decrypted from EncryptedPrivateKeyPem using the partner's stored SecretHash as the passphrase).
    string GenerateAccessToken(PartnerEntity partner, out DateTime expiresAt);

    // Validates a partner access token using that partner's public key. Throws on failure.
    // Callers must resolve the correct PartnerEntity themselves — typically via
    // GetUnvalidatedPartnerId to read the (unverified) subject claim before signature checks.
    Task<TokenValidationResult> ValidateAccessTokenAsync(string token, PartnerEntity partner);

    // Reads the subject (ClientId) claim from a token WITHOUT verifying its signature.
    // Used only to look up which partner's public key to validate against next.
    // Returns null if the token cannot be parsed as a JWT.
    string GetUnvalidatedPartnerId(string token);

    // SHA256 (base64) hash used for storing / comparing client secrets.
    string HashSecret(string secret);

    // Provisions a new partner: generates a 2048-bit RSA keypair, derives SecretHash from
    // partnerSecret, encrypts the private key with SecretHash, and produces the partner's
    // credential — an RSA-SHA256 signature over "{partnerId}:{SecretHash}" (stored/submitted as
    // PartnerSignature). Returns (publicKeyPem, encryptedPrivateKeyPem, secretHash, partnerSignature).
    (string PublicKeyPem, string EncryptedPrivateKeyPem, string SecretHash, string PartnerSignature) GeneratePartnerKeyPair(string partnerId, string partnerSecret);

    // Verifies partner credentials for the client-credentials grant.
    //
    // The partner presents PartnerSignature (request body) — an RSA-SHA256 signature over
    // "{PartnerId}:{SecretHash}" — and its public key (X-Partner-Public-Key header). The header
    // key must equal the stored PublicKeyPem (normalized to SPKI DER); partnerSignature must
    // equal the stored PartnerSignature (constant-time) AND RSA-verify against the public key
    // over "{PartnerId}:{SecretHash}". All must pass.
    //
    // Returns false on any mismatch or format failure so the caller can return 401 without
    // leaking which check failed.
    bool VerifyPartnerCredentials(PartnerEntity partner, string partnerSignature, string publicKeyPem);
}
