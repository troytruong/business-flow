using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace CmsBlazor.Identity.WebApi.Models;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    // One of CmsBlazor.PublicSite.Security.Enums.ConsumerRoles' member names -- the consumer picks
    // this on the registration form (Register.razor), rather than every self-registered consumer
    // defaulting to the same role. A plain string, not the enum itself, since this is the wire
    // shape posted from PublicSite.WebUI.
    public string Role { get; set; } = string.Empty;

    // Both required (must be true) for PublicSiteAuthController.Register to create the account --
    // see the registration form's two consent checkboxes. Recorded as ConsumerConsentEntity rows
    // (ConsumerConsentType.AdminContact/PrivacyPolicy, both OptIn) plus a matching history row each,
    // not as a plain column on ConsumerIdentityEntity -- see ConsumerConsentEntity's own comment for
    // why "current status" and "every change ever made" are two separate tables.
    public bool AllowAdminContact { get; set; }
    public bool AcceptPrivacyPolicy { get; set; }

    // Proves this Email was verified via RequestRegistrationOtpRequest/VerifyRegistrationOtpRequest
    // immediately before this call -- see IConsumerRegistrationVerificationService. Never typed in
    // by the consumer; Register.razor carries it through as component state from the verify-otp
    // step straight into this call. Register rejects the account creation outright if it doesn't
    // consume a still-valid token for this exact email.
    public string VerificationToken { get; set; } = string.Empty;
}

public class RequestRegistrationOtpRequest
{
    public string Email { get; set; } = string.Empty;
}

public class VerifyRegistrationOtpRequest
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}

public class RevokeTokenRequest
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class VerifyForgotPasswordOtpRequest
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

public class RequestPasswordResetOtpRequest
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class AuthTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }

    // True when this consumer must change their password before doing anything else -- set by an
    // admin-triggered reset (ConsumerIdentityEntity.MustChangePassword). The WebUI forces a
    // redirect to /change-password when this is true rather than letting them into the app.
    public bool MustChangePassword { get; set; }
}

public class PartnerTokenRequest
{
    // PartnerId and PartnerSignature are issued to the partner at provisioning; the partner
    // stores them and sends them on every call. The partner's public key is sent separately
    // in the X-Partner-Public-Key header (not in the body).
    public string PartnerId { get; set; } = string.Empty;

    // The partner's credential: a base64 RSA-SHA256 signature over "{PartnerId}:{SecretHash}".
    // Compared against the stored value and RSA-verified against the partner's public key.
    public string PartnerSignature { get; set; } = string.Empty;
}

public class PartnerTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = JwtBearerDefaults.AuthenticationScheme;
    public string Scope { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
