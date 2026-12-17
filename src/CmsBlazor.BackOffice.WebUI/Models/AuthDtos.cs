namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors CmsBlazor.Identity.WebApi.Models.LoginRequest.
public sealed class LoginRequestDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

// Mirrors CmsBlazor.Identity.WebApi.Models.AuthTokenResponse.
public sealed class AuthTokenDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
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
