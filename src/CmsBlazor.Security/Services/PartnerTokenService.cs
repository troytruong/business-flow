using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Security.Options;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Security.Services;

public sealed class PartnerTokenService : IPartnerTokenService
{
    public const string ScopeClaimType = "scope";

    private readonly PartnerJwtOptions _options;

    public PartnerTokenService(PartnerJwtOptions options)
    {
        _options = options;
    }

    // ── JWT access-token lifecycle ──────────────────────────────────────────

    // Signs with the partner's own private key, decrypted from EncryptedPrivateKeyPem using a
    // passphrase derived from the partner's stored SecretHash AND the server-held
    // PrivateKeyPepper (config, never stored in the Partners table) — so DB read access alone
    // (which exposes SecretHash) is not sufficient to decrypt the private key. Call only after
    // VerifyPartnerCredentials.
    public string GenerateAccessToken(PartnerEntity partner, out DateTime expiresAt)
    {
        var now = DateTimeOffset.UtcNow;
        expiresAt = now.AddMinutes(_options.AccessTokenExpirationMinutes).UtcDateTime;

        Claim[] claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, partner.PartnerId),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(JwtRegisteredClaimNames.Name, partner.Name),
            new Claim(ScopeClaimType, partner.Scopes ?? string.Empty)
        ];

        using var partnerPrivateRsa = RSA.Create();
        var pemPassphrase = DerivePemPassphrase(partner.SecretHash);
        partnerPrivateRsa.ImportFromEncryptedPem(partner.EncryptedPrivateKeyPem, Encoding.UTF8.GetBytes(pemPassphrase));
        // CacheSignatureProviders must be off: this key is a fresh RSA instance disposed at the
        // end of this method, but every partner's decrypted key is bit-identical across calls, so
        // Microsoft.IdentityModel.Tokens' default cache would key a hit off that shared material
        // and hand a later call a signature provider wrapping this (by then disposed) instance,
        // throwing ObjectDisposedException intermittently.
        var signingKey = new RsaSecurityKey(partnerPrivateRsa)
        {
            CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false }
        };
        var signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Reads the subject claim without verifying the signature, so the caller can look
    // up which partner's public key to validate against.
    public string GetUnvalidatedPartnerId(string token)
    {
        try
        {
            return new JwtSecurityTokenHandler().ReadJwtToken(token).Subject;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    // Validates the token's signature using the given partner's public key. The caller
    // is responsible for making sure `partner` is the one the token actually claims to
    // be for (e.g. resolved via GetUnvalidatedPartnerId immediately beforehand).
    public async Task<TokenValidationResult> ValidateAccessTokenAsync(string token, PartnerEntity partner)
    {
        using var partnerPublicRsa = RSA.Create();
        partnerPublicRsa.ImportFromPem(partner.PublicKeyPem);

        // Same CacheSignatureProviders=false requirement as GenerateAccessToken's signing key —
        // see the comment there. Without it, this partner's public key (bit-identical across
        // calls) can hit a cached provider wrapping an already-disposed RSA from an earlier
        // validation, intermittently swallowed into TokenValidationResult.IsValid=false.
        var verificationKey = new RsaSecurityKey(partnerPublicRsa)
        {
            CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false }
        };

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = verificationKey
        };

        var handler = new JwtSecurityTokenHandler();
        var result = await handler.ValidateTokenAsync(token, validationParameters);

        if (result.SecurityToken is not JwtSecurityToken jwt ||
            !jwt.Header.Alg.Equals(SecurityAlgorithms.RsaSha256, StringComparison.InvariantCultureIgnoreCase) ||
            !string.Equals(jwt.Subject, partner.PartnerId, StringComparison.Ordinal))
        {
            throw new SecurityTokenException("Invalid partner token.");
        }

        return result;
    }

    // ── Per-partner keypair generation ───────────────────────────────────────

    // Provisions a new partner: generates a 2048-bit RSA keypair, derives SecretHash from the
    // secret, encrypts the private key with a passphrase derived from SecretHash + the server's
    // PrivateKeyPepper, and produces the partner's credential — an RSA-SHA256 signature over
    // "{partnerId}:{SecretHash}" (the value stored as and submitted as PartnerSignature). Returns
    // (publicKeyPem, encryptedPrivateKeyPem, secretHash, partnerSignature).
    public (string PublicKeyPem, string EncryptedPrivateKeyPem, string SecretHash, string PartnerSignature) GeneratePartnerKeyPair(string partnerId, string partnerSecret)
    {
        using var rsa = RSA.Create(2048);

        // Export the public key as SPKI PEM (no passphrase needed for the public key).
        var publicKeyPem = rsa.ExportSubjectPublicKeyInfoPem();

        var secretHash = HashSecret(partnerSecret);
        var pemPassphrase = DerivePemPassphrase(secretHash);

        // Export the private key as PKCS#8 PEM encrypted with the derived passphrase
        // (AES-256-CBC + SHA-256) — NOT SecretHash directly, so the Partners row alone
        // (SecretHash + EncryptedPrivateKeyPem) can't decrypt it without PrivateKeyPepper.
        var encryptedPrivateKeyPem = rsa.ExportEncryptedPkcs8PrivateKeyPem(
            Encoding.UTF8.GetBytes(pemPassphrase),
            new PbeParameters(
                PbeEncryptionAlgorithm.Aes256Cbc,
                HashAlgorithmName.SHA256,
                iterationCount: 100_000));

        // The credential: sign "{partnerId}:{secretHash}" with the fresh private key.
        var signature = Convert.ToBase64String(
            rsa.SignData(BuildSignaturePayload(partnerId, secretHash), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

        return (publicKeyPem, encryptedPrivateKeyPem, secretHash, signature);
    }

    // Canonical payload the partner's credential signs / is verified against.
    private static byte[] BuildSignaturePayload(string partnerId, string secretHash)
    {
        return Encoding.UTF8.GetBytes($"{partnerId}:{secretHash}");
    }

    // PEM passphrase for a partner's private key: HMAC-SHA256(key: PrivateKeyPepper,
    // message: secretHash). Binding to the server-held pepper (config, not the Partners table)
    // means DB read access alone — which exposes SecretHash — is not sufficient to decrypt
    // EncryptedPrivateKeyPem; the pepper must also be compromised.
    private string DerivePemPassphrase(string secretHash)
    {
        var hmacBytes = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(_options.PrivateKeyPepper),
            Encoding.UTF8.GetBytes(secretHash));
        return Convert.ToBase64String(hmacBytes);
    }

    // ── Partner credential verification ─────────────────────────────────────

    // Verifies the partner credentials presented to POST /api/partner/token:
    //   • publicKeyPem (X-Partner-Public-Key header) is the same key as the stored PublicKeyPem
    //     (normalized to SPKI DER, so header formatting/whitespace doesn't matter),
    //   • partnerSignature (request body) matches the stored PartnerSignature (constant-time), AND
    //   • partnerSignature is a valid RSA-SHA256 signature over "{PartnerId}:{SecretHash}" under
    //     the partner's public key.
    // All must pass. Returns false on any mismatch or format failure.
    public bool VerifyPartnerCredentials(PartnerEntity partner, string partnerSignature, string publicKeyPem)
    {
        if (string.IsNullOrEmpty(partnerSignature) || string.IsNullOrEmpty(publicKeyPem))
        {
            return false;
        }

        try
        {
            using var submittedKey = RSA.Create();
            submittedKey.ImportFromPem(publicKeyPem);
            using var storedKey = RSA.Create();
            storedKey.ImportFromPem(partner.PublicKeyPem);

            // Public keys aren't secret, so a plain byte compare of the normalized DER is fine.
            var publicKeyMatches = submittedKey.ExportSubjectPublicKeyInfo()
                .SequenceEqual(storedKey.ExportSubjectPublicKeyInfo());

            // Constant-time compare of the submitted signature against the stored one.
            var signatureMatches = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(partnerSignature),
                Encoding.UTF8.GetBytes(partner.PartnerSignature ?? string.Empty));

            // Cryptographic RSA verification of the signature over "{PartnerId}:{SecretHash}".
            var payload = BuildSignaturePayload(partner.PartnerId, partner.SecretHash);
            var signatureValid = storedKey.VerifyData(
                payload, Convert.FromBase64String(partnerSignature), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

            return publicKeyMatches && signatureMatches && signatureValid;
        }
        catch
        {
            // Any parsing or cryptographic error is treated as invalid.
            return false;
        }
    }

    // ── Shared utilities ─────────────────────────────────────────────────────

    public string HashSecret(string secret)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        return Convert.ToBase64String(bytes);
    }
}
