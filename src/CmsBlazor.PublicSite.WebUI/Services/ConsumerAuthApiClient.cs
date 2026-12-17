using CmsBlazor.PublicSite.WebUI.Models;

namespace CmsBlazor.PublicSite.WebUI.Services;

public sealed record AuthResult(bool Success, AuthTokenDto? Token, string? Error);

public sealed record OtpFlowResult(bool Success, string? Error);

public sealed record RegistrationOtpVerifyClientResult(bool Success, string? Error, string? VerificationToken);

// Calls Identity.WebApi's publicsite.auth.* actions on behalf of the browser user, fronted by
// this app's own partner identity (see PartnerTokenClient) -- CmsPartnerAuthorizeAttribute gates
// register/login and a consumer's browser can never hold the partner credential itself.
public sealed class ConsumerAuthApiClient
{
    private readonly HttpClient _httpClient;
    private readonly PartnerTokenClient _partnerTokenClient;

    public ConsumerAuthApiClient(HttpClient httpClient, PartnerTokenClient partnerTokenClient)
    {
        _httpClient = httpClient;
        _partnerTokenClient = partnerTokenClient;
    }

    public Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
        => SendAsync("/api/publicsite/auth/login", "publicsite.auth.login",
            new LoginRequestDto { Email = email, Password = password }, cancellationToken);

    public Task<AuthResult> RegisterAndLoginAsync(string email, string password, string fullName, string role, bool allowAdminContact, bool acceptPrivacyPolicy, string verificationToken, CancellationToken cancellationToken = default)
        => SendAsync("/api/publicsite/auth/register", "publicsite.auth.register",
            new RegisterRequestDto { Email = email, Password = password, FullName = fullName, Role = role, AllowAdminContact = allowAdminContact, AcceptPrivacyPolicy = acceptPrivacyPolicy, VerificationToken = verificationToken }, cancellationToken);

    // Step 1 of registration email verification -- see IConsumerRegistrationVerificationService.
    public Task<OtpFlowResult> RequestRegistrationOtpAsync(string email, CancellationToken cancellationToken = default)
        => SendOtpFlowAsync("/api/publicsite/auth/register/send-otp", "publicsite.auth.register",
            new RequestRegistrationOtpRequestDto { Email = email }, cancellationToken);

    // Step 2: unlike the other OTP flows above, a successful response here carries data (the
    // VerificationToken RegisterAndLoginAsync needs), so this can't reuse SendOtpFlowAsync, which
    // discards the response body.
    public async Task<RegistrationOtpVerifyClientResult> VerifyRegistrationOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        var partnerToken = await _partnerTokenClient.GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/register/verify-otp")
        {
            Content = JsonContent.Create(new VerifyRegistrationOtpRequestDto { Email = email, Otp = otp }, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Token", partnerToken);
        request.Headers.Add("X-Scope", "publicsite.auth.register");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            return new RegistrationOtpVerifyClientResult(false, string.IsNullOrWhiteSpace(errorBody)
                ? $"Request failed with status {(int)response.StatusCode}."
                : errorBody, null);
        }

        var body = await response.Content.ReadFromJsonAsync<RegistrationOtpVerifyResultDto>(JsonDefaults.Options, cancellationToken);
        return body is null
            ? new RegistrationOtpVerifyClientResult(false, "Verification response body was empty.", null)
            : new RegistrationOtpVerifyClientResult(true, null, body.VerificationToken);
    }

    public Task<OtpFlowResult> ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
        => SendOtpFlowAsync("/api/publicsite/auth/forgot-password", "publicsite.auth.forgotpassword",
            new ForgotPasswordRequestDto { Email = email }, cancellationToken);

    public Task<OtpFlowResult> VerifyForgotPasswordOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
        => SendOtpFlowAsync("/api/publicsite/auth/forgot-password/verify-otp", "publicsite.auth.forgotpassword.verify",
            new VerifyForgotPasswordOtpRequestDto { Email = email, Otp = otp }, cancellationToken);

    public Task<OtpFlowResult> RequestPasswordResetOtpAsync(string email, string token, CancellationToken cancellationToken = default)
        => SendOtpFlowAsync("/api/publicsite/auth/reset-password/send-otp", "publicsite.auth.resetpassword.otp",
            new RequestPasswordResetOtpRequestDto { Email = email, Token = token }, cancellationToken);

    public Task<OtpFlowResult> ResetPasswordAsync(string email, string token, string otp, string newPassword, CancellationToken cancellationToken = default)
        => SendOtpFlowAsync("/api/publicsite/auth/reset-password", "publicsite.auth.resetpassword",
            new ResetPasswordRequestDto { Email = email, Token = token, Otp = otp, NewPassword = newPassword }, cancellationToken);

    // Unlike every other method here, this is gated by the CONSUMER'S OWN access token
    // ([CmsPublicSiteAuthorize], no partner scope) -- they're already logged in (with the
    // temporary password an admin just set), not an anonymous caller needing the partner identity
    // to even reach the endpoint.
    public async Task<OtpFlowResult> ChangePasswordAsync(string consumerAccessToken, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/publicsite/auth/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequestDto { CurrentPassword = currentPassword, NewPassword = newPassword }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", consumerAccessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return new OtpFlowResult(true, null);
        }

        var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
        return new OtpFlowResult(false, string.IsNullOrWhiteSpace(errorBody)
            ? $"Request failed with status {(int)response.StatusCode}."
            : errorBody);
    }

    private async Task<OtpFlowResult> SendOtpFlowAsync(string path, string scope, object body, CancellationToken cancellationToken)
    {
        var partnerToken = await _partnerTokenClient.GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Token", partnerToken);
        request.Headers.Add("X-Scope", scope);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return new OtpFlowResult(true, null);
        }

        var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
        return new OtpFlowResult(false, string.IsNullOrWhiteSpace(errorBody)
            ? $"Request failed with status {(int)response.StatusCode}."
            : errorBody);
    }

    private async Task<AuthResult> SendAsync(string path, string scope, object body, CancellationToken cancellationToken)
    {
        var partnerToken = await _partnerTokenClient.GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Token", partnerToken);
        request.Headers.Add("X-Scope", scope);

        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            return new AuthResult(false, null, string.IsNullOrWhiteSpace(errorBody)
                ? $"Request failed with status {(int)response.StatusCode}."
                : errorBody);
        }

        // register returns { id, email } (no tokens) -- log in immediately after so the caller
        // always gets a usable session either way.
        if (path.EndsWith("/register", StringComparison.Ordinal))
        {
            var registerBody = (RegisterRequestDto)body;
            return await LoginAsync(registerBody.Email, registerBody.Password, cancellationToken);
        }

        var token = await response.Content.ReadFromJsonAsync<AuthTokenDto>(JsonDefaults.Options, cancellationToken);
        return token is null
            ? new AuthResult(false, null, "Login response body was empty.")
            : new AuthResult(true, token, null);
    }
}
