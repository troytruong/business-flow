namespace CmsBlazor.PublicSite.WebUI.Models;

// Mirrors CmsBlazor.Identity.WebApi.Models.LoginRequest.
public sealed class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.RegisterRequest.
public sealed class RegisterRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool AllowAdminContact { get; set; }
    public bool AcceptPrivacyPolicy { get; set; }
    public string VerificationToken { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.RequestRegistrationOtpRequest.
public sealed class RequestRegistrationOtpRequestDto
{
    public string Email { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.VerifyRegistrationOtpRequest.
public sealed class VerifyRegistrationOtpRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

// Mirrors the { VerificationToken } shape PublicSiteAuthController.VerifyRegistrationOtp returns.
public sealed class RegistrationOtpVerifyResultDto
{
    public string VerificationToken { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.AuthTokenResponse.
public sealed class AuthTokenDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool MustChangePassword { get; set; }
}

// Mirrors CmsBlazor.Identity.WebApi.Models.PartnerTokenRequest / PartnerTokenResponse.
public sealed class PartnerTokenRequestDto
{
    public string PartnerId { get; set; } = string.Empty;
    public string PartnerSignature { get; set; } = string.Empty;
}

public sealed class PartnerTokenResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public string Scope { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

// Mirrors CmsBlazor.Identity.WebApi.Models.ForgotPasswordRequest.
public sealed class ForgotPasswordRequestDto
{
    public string Email { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.VerifyForgotPasswordOtpRequest.
public sealed class VerifyForgotPasswordOtpRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.RequestPasswordResetOtpRequest.
public sealed class RequestPasswordResetOtpRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.ResetPasswordRequest.
public sealed class ResetPasswordRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Otp { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.ChangePasswordRequest.
public sealed class ChangePasswordRequestDto
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
