using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;

namespace CmsBlazor.E2E.Tests.Identity;

[Collection("E2E")]
public sealed class PublicSiteAuthControllerTests
{
    private readonly E2EFixture _fx;

    public PublicSiteAuthControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task PublicSite_register_then_login_returns_a_working_token_for_a_brand_new_consumer()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = $"e2e-{Guid.NewGuid():N}@example.com";

        // Drives the real send-otp -> Mailpit capture -> verify-otp -> register chain -- Register
        // hard-requires a verified email now, see ConsumerRegistrationVerificationService.
        await _fx.RegisterConsumerViaEmailVerificationAsync(email, fullName: "Fresh E2E Consumer");

        using var loginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/login", partnerToken, "publicsite.auth.login");
        loginRequest.Content = JsonContent.Create(new { email, password = "E2ePassw0rd!" }, options: JsonDefaults.Options);
        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        Assert.NotNull(tokens);
        Assert.False(string.IsNullOrWhiteSpace(tokens!.AccessToken));
    }

    [Theory]
    [InlineData("NDISParticipant")]
    [InlineData("NDISProvider")]
    [InlineData("NDISSupportCoordinator")]
    public async Task PublicSite_register_assigns_the_chosen_role(string role)
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = $"e2e-role-{Guid.NewGuid():N}@example.com";

        await _fx.RegisterConsumerViaEmailVerificationAsync(email, fullName: "Role Choice Consumer", role: role);

        using var loginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/login", partnerToken, "publicsite.auth.login");
        loginRequest.Content = JsonContent.Create(new { email, password = "E2ePassw0rd!" }, options: JsonDefaults.Options);
        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);

        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(tokens!.AccessToken);
        Assert.Contains(jwt.Claims, c => c.Type == System.Security.Claims.ClaimTypes.Role && c.Value == role);
    }

    [Fact]
    public async Task PublicSite_register_with_an_unassignable_role_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;

        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/register", partnerToken, "publicsite.auth.register");
        request.Content = JsonContent.Create(new { email = $"e2e-badrole-{Guid.NewGuid():N}@example.com", password = "E2ePassw0rd!", fullName = "Bad Role Consumer", role = "NotARealRole", allowAdminContact = true, acceptPrivacyPolicy = true }, options: JsonDefaults.Options);
        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublicSite_register_without_admin_contact_consent_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;

        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/register", partnerToken, "publicsite.auth.register");
        request.Content = JsonContent.Create(new { email = $"e2e-noconsent-{Guid.NewGuid():N}@example.com", password = "E2ePassw0rd!", fullName = "No Consent Consumer", role = "NDISParticipant", allowAdminContact = false, acceptPrivacyPolicy = true }, options: JsonDefaults.Options);
        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublicSite_register_without_privacy_policy_consent_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;

        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/register", partnerToken, "publicsite.auth.register");
        request.Content = JsonContent.Create(new { email = $"e2e-noprivacy-{Guid.NewGuid():N}@example.com", password = "E2ePassw0rd!", fullName = "No Privacy Consent Consumer", role = "NDISParticipant", allowAdminContact = true, acceptPrivacyPolicy = false }, options: JsonDefaults.Options);
        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublicSite_registering_the_same_email_twice_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = $"e2e-dup-{Guid.NewGuid():N}@example.com";

        await _fx.RegisterConsumerViaEmailVerificationAsync(email, fullName: "Dup Consumer");

        // Now that Register requires a verified email, the earliest point that ever sees a
        // duplicate is RequestRegistrationOtpAsync's own check -- there's no OTP to capture a
        // second time because none is ever sent for an already-registered email, see
        // ConsumerRegistrationVerificationService.
        using var secondSendOtpRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/register/send-otp", partnerToken, "publicsite.auth.register");
        secondSendOtpRequest.Content = JsonContent.Create(new { email }, options: JsonDefaults.Options);
        using var secondSendOtpResponse = await _fx.IdentityApi.SendAsync(secondSendOtpRequest);

        Assert.Equal(HttpStatusCode.BadRequest, secondSendOtpResponse.StatusCode);
    }

    [Fact]
    public async Task Partner_scoped_to_login_only_cannot_call_register()
    {
        // TestConfig's e2e-tests partner is granted all three scopes; a request whose X-Scope
        // doesn't match ANY of the partner's granted scopes must still be rejected regardless of
        // which action it targets.
        var partnerToken = _fx.PartnerAccessToken;

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/register")
        {
            Content = JsonContent.Create(new { email = $"e2e-{Guid.NewGuid():N}@example.com", password = "E2ePassw0rd!", fullName = "Wrong Scope", role = "NDISParticipant", allowAdminContact = true, acceptPrivacyPolicy = true }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", partnerToken);
        request.Headers.Add("X-Scope", "backoffice.auth.login"); // valid scope for THIS partner, but wrong for this action

        using var response = await _fx.IdentityApi.SendAsync(request);

        // Authenticated (valid partner token) but not authorized for THIS action -> 403, not 401
        // (401 is reserved for "no/invalid token at all", see BackOfficeAuthControllerTests).
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_returns_a_generic_success_message_for_an_unknown_email()
    {
        // Deliberately does NOT also call this for a REGISTERED email here: unlike an unknown
        // email (a silent no-op, see RequestForgotPasswordOtpAsync), a real one falls through to
        // an actual SMTP send. E2EFixture DOES capture real emails now (see Mailpit/
        // WaitForOtpEmailAsync, added for registration email verification), but forgot-password's
        // own success path still isn't exercised here -- ConsumerPasswordResetServiceTests
        // (function test) already covers the registered-email case end to end, proving both paths
        // report the same generic outcome, so there's nothing this fact would add by also driving
        // it for real.
        var partnerToken = _fx.PartnerAccessToken;
        var unknownEmail = $"e2e-unknown-{Guid.NewGuid():N}@example.com";

        using var unknownResponse = await ForgotPasswordAsync(partnerToken, unknownEmail);
        Assert.Equal(HttpStatusCode.OK, unknownResponse.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_actions_are_gated_by_their_own_specific_scope()
    {
        // TestConfig's e2e-tests partner is granted every publicsite scope, so this proves the
        // per-action scope check itself, not a missing grant -- a header requesting a DIFFERENT
        // action's scope must still be rejected.
        var partnerToken = _fx.PartnerAccessToken;

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/forgot-password")
        {
            Content = JsonContent.Create(new { email = $"e2e-{Guid.NewGuid():N}@example.com" }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", partnerToken);
        request.Headers.Add("X-Scope", "publicsite.auth.login"); // valid scope for this partner, wrong for this action

        using var response = await _fx.IdentityApi.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task VerifyForgotPasswordOtp_with_the_wrong_code_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = await RegisterFreshConsumerAsync();

        // Deliberately never calls forgot-password first (that sends a real, uninterceptable SMTP
        // email from this HTTP-only fixture -- see ForgotPassword_returns_a_generic_success_message
        // _for_an_unknown_email). Not needed here anyway: TryConsumeOtpAsync looks up a matching,
        // unexpired, unused OTP row and finds none regardless of whether one was ever requested, so
        // this still proves the same wrong-code rejection. ConsumerPasswordResetServiceTests
        // (function test) covers the real success path with a captured email.
        using var verifyRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/forgot-password/verify-otp", partnerToken, "publicsite.auth.forgotpassword.verify");
        verifyRequest.Content = JsonContent.Create(new { email, otp = "000000" }, options: JsonDefaults.Options);
        using var verifyResponse = await _fx.IdentityApi.SendAsync(verifyRequest);

        Assert.Equal(HttpStatusCode.BadRequest, verifyResponse.StatusCode);
    }

    [Fact]
    public async Task VerifyRegistrationOtp_with_the_wrong_code_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = $"e2e-regotp-wrong-{Guid.NewGuid():N}@example.com";

        // Same reasoning as VerifyForgotPasswordOtp_with_the_wrong_code_is_rejected above: no need
        // to call send-otp first, since the lookup finds no matching row regardless. The real
        // success path (send-otp -> Mailpit capture -> verify-otp -> register) is what every
        // RegisterConsumerViaEmailVerificationAsync call in this file already drives for real.
        using var verifyRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/register/verify-otp", partnerToken, "publicsite.auth.register");
        verifyRequest.Content = JsonContent.Create(new { email, otp = "000000" }, options: JsonDefaults.Options);
        using var verifyResponse = await _fx.IdentityApi.SendAsync(verifyRequest);

        Assert.Equal(HttpStatusCode.BadRequest, verifyResponse.StatusCode);
    }

    [Fact]
    public async Task Register_without_a_verified_email_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;

        // A valid role and both consents, but no send-otp/verify-otp call ever happened for this
        // email -- ConsumeRegistrationVerificationTokenAsync finds nothing to consume.
        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/register", partnerToken, "publicsite.auth.register");
        request.Content = JsonContent.Create(new { email = $"e2e-unverified-{Guid.NewGuid():N}@example.com", password = "E2ePassw0rd!", fullName = "Unverified Consumer", role = "NDISParticipant", allowAdminContact = true, acceptPrivacyPolicy = true, verificationToken = "not-a-real-token" }, options: JsonDefaults.Options);
        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RequestPasswordResetOtp_with_a_garbage_reset_token_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = await RegisterFreshConsumerAsync();

        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/reset-password/send-otp", partnerToken, "publicsite.auth.resetpassword.otp");
        request.Content = JsonContent.Create(new { email, token = "not-a-real-reset-token" }, options: JsonDefaults.Options);
        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_with_the_wrong_otp_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = await RegisterFreshConsumerAsync();

        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/reset-password", partnerToken, "publicsite.auth.resetpassword");
        request.Content = JsonContent.Create(new { email, token = "not-a-real-reset-token", otp = "000000", newPassword = "NewPassw0rd!" }, options: JsonDefaults.Options);
        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_round_trip_lets_a_freshly_logged_in_consumer_set_a_new_password()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = $"e2e-changepw-{Guid.NewGuid():N}@example.com";
        const string originalPassword = "E2ePassw0rd!";
        const string newPassword = "AnotherPassw0rd!2";

        await _fx.RegisterConsumerViaEmailVerificationAsync(email, password: originalPassword, fullName: "Change Password Consumer");

        var accessToken = await LoginAsync(partnerToken, email, originalPassword);

        // Gated by the consumer's OWN access token, not a partner scope -- see
        // PublicSiteAuthController.ChangePassword.
        using var changeRequest = new HttpRequestMessage(HttpMethod.Put, "/api/publicsite/auth/change-password")
        {
            Content = JsonContent.Create(new { currentPassword = originalPassword, newPassword }, options: JsonDefaults.Options)
        };
        changeRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var changeResponse = await _fx.IdentityApi.SendAsync(changeRequest);
        Assert.Equal(HttpStatusCode.OK, changeResponse.StatusCode);

        using var oldPasswordLoginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/login", partnerToken, "publicsite.auth.login");
        oldPasswordLoginRequest.Content = JsonContent.Create(new { email, password = originalPassword }, options: JsonDefaults.Options);
        using var oldPasswordLoginResponse = await _fx.IdentityApi.SendAsync(oldPasswordLoginRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordLoginResponse.StatusCode);

        using var newPasswordLoginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/login", partnerToken, "publicsite.auth.login");
        newPasswordLoginRequest.Content = JsonContent.Create(new { email, password = newPassword }, options: JsonDefaults.Options);
        using var newPasswordLoginResponse = await _fx.IdentityApi.SendAsync(newPasswordLoginRequest);
        Assert.Equal(HttpStatusCode.OK, newPasswordLoginResponse.StatusCode);
        var tokens = await newPasswordLoginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        Assert.False(tokens!.MustChangePassword);
    }

    [Fact]
    public async Task PublicSite_refresh_and_revoke_round_trip_succeeds()
    {
        var partnerToken = _fx.PartnerAccessToken;
        var email = $"e2e-refresh-{Guid.NewGuid():N}@example.com";
        const string password = "E2ePassw0rd!";

        await _fx.RegisterConsumerViaEmailVerificationAsync(email, password: password, fullName: "Refresh Revoke Consumer");

        using var loginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/login", partnerToken, "publicsite.auth.login");
        loginRequest.Content = JsonContent.Create(new { email, password }, options: JsonDefaults.Options);
        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        Assert.NotNull(tokens);

        // Refresh/revoke need the consumer's OWN PublicSite JWT (CmsPublicSiteAuthorize), not the
        // partner token -- mirrors BackOfficeAuthControllerTests' equivalent round trip.
        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/refresh")
        {
            Content = JsonContent.Create(new { accessToken = tokens!.AccessToken, refreshToken = tokens.RefreshToken }, options: JsonDefaults.Options)
        };
        refreshRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        using var refreshResponse = await _fx.IdentityApi.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        Assert.NotNull(refreshed);
        Assert.False(string.IsNullOrWhiteSpace(refreshed!.AccessToken));

        using var revokeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/revoke")
        {
            Content = JsonContent.Create(new { accessToken = refreshed.AccessToken, refreshToken = refreshed.RefreshToken }, options: JsonDefaults.Options)
        };
        revokeRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        using var revokeResponse = await _fx.IdentityApi.SendAsync(revokeRequest);
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        // The revoked refresh token must no longer work.
        using var reuseRequest = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/refresh")
        {
            Content = JsonContent.Create(new { accessToken = refreshed.AccessToken, refreshToken = refreshed.RefreshToken }, options: JsonDefaults.Options)
        };
        reuseRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        using var reuseResponse = await _fx.IdentityApi.SendAsync(reuseRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
    }

    private async Task<string> RegisterFreshConsumerAsync()
    {
        var email = $"e2e-{Guid.NewGuid():N}@example.com";
        await _fx.RegisterConsumerViaEmailVerificationAsync(email, fullName: "Forgot Password Consumer");
        return email;
    }

    private async Task<string> LoginAsync(string partnerToken, string email, string password)
    {
        using var loginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/login", partnerToken, "publicsite.auth.login");
        loginRequest.Content = JsonContent.Create(new { email, password }, options: JsonDefaults.Options);
        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        return tokens!.AccessToken;
    }

    private Task<HttpResponseMessage> ForgotPasswordAsync(string partnerToken, string email)
    {
        var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/publicsite/auth/forgot-password", partnerToken, "publicsite.auth.forgotpassword");
        request.Content = JsonContent.Create(new { email }, options: JsonDefaults.Options);
        return _fx.IdentityApi.SendAsync(request);
    }

    private static HttpRequestMessage NewPartnerScopedRequest(HttpMethod method, string path, string partnerToken, string scope)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", partnerToken);
        request.Headers.Add("X-Scope", scope);
        return request;
    }
}
