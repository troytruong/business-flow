using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;

namespace CmsBlazor.E2E.Tests.Identity;

[Collection("E2E")]
public sealed class BackOfficeAuthControllerTests
{
    private readonly E2EFixture _fx;

    public BackOfficeAuthControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task BackOffice_login_without_a_partner_token_is_rejected()
    {
        using var response = await _fx.IdentityApi.PostAsJsonAsync(
            "/api/backoffice/auth/login",
            new { email = TestConfig.SeededAdminEmail, password = TestConfig.SeededAdminPassword },
            JsonDefaults.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task BackOffice_login_refresh_and_revoke_round_trip_succeeds()
    {
        var partnerToken = _fx.PartnerAccessToken;

        using var loginRequest = NewPartnerScopedRequest(HttpMethod.Post, "/api/backoffice/auth/login", partnerToken, "backoffice.auth.login");
        loginRequest.Content = JsonContent.Create(new { email = TestConfig.SeededAdminEmail, password = TestConfig.SeededAdminPassword }, options: JsonDefaults.Options);

        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        Assert.NotNull(tokens);
        Assert.False(string.IsNullOrWhiteSpace(tokens!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));

        // Refresh needs a valid BackOffice JWT (CmsBackOfficeAuthorize), not the partner token.
        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/backoffice/auth/refresh")
        {
            Content = JsonContent.Create(new { accessToken = tokens.AccessToken, refreshToken = tokens.RefreshToken }, options: JsonDefaults.Options)
        };
        refreshRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        using var refreshResponse = await _fx.IdentityApi.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        Assert.NotNull(refreshed);
        Assert.False(string.IsNullOrWhiteSpace(refreshed!.AccessToken));

        // Revoke needs the (still-valid) BackOffice JWT too, same as refresh.
        using var revokeRequest = new HttpRequestMessage(HttpMethod.Post, "/api/backoffice/auth/revoke")
        {
            Content = JsonContent.Create(new { accessToken = refreshed.AccessToken, refreshToken = refreshed.RefreshToken }, options: JsonDefaults.Options)
        };
        revokeRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        using var revokeResponse = await _fx.IdentityApi.SendAsync(revokeRequest);
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        // The revoked refresh token must no longer work.
        using var reuseRequest = new HttpRequestMessage(HttpMethod.Post, "/api/backoffice/auth/refresh")
        {
            Content = JsonContent.Create(new { accessToken = refreshed.AccessToken, refreshToken = refreshed.RefreshToken }, options: JsonDefaults.Options)
        };
        reuseRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        using var reuseResponse = await _fx.IdentityApi.SendAsync(reuseRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
    }

    [Fact]
    public async Task BackOffice_login_with_wrong_password_is_rejected()
    {
        var partnerToken = _fx.PartnerAccessToken;
        using var request = NewPartnerScopedRequest(HttpMethod.Post, "/api/backoffice/auth/login", partnerToken, "backoffice.auth.login");
        request.Content = JsonContent.Create(new { email = TestConfig.SeededAdminEmail, password = "definitely-wrong" }, options: JsonDefaults.Options);

        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpRequestMessage NewPartnerScopedRequest(HttpMethod method, string path, string partnerToken, string scope)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", partnerToken);
        request.Headers.Add("X-Scope", scope);
        return request;
    }
}
