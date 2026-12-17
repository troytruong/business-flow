using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

[Collection("E2E")]
public sealed class ConsumerProfileControllerTests
{
    private readonly E2EFixture _fx;

    public ConsumerProfileControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task GetMyConsumerProfile_and_UpdateFullName_round_trip_succeeds()
    {
        // A dedicated, freshly registered consumer -- not _fx.ConsumerAccessToken, since that
        // account is shared read/write state across the whole "E2E" collection and this test
        // mutates FullName, which other tests could otherwise observe changing out from under them.
        var (email, token, fullName) = await RegisterAndLoginConsumerAsync();

        using var getRequest = NewAuthorizedRequest(HttpMethod.Get, "/api/consumerprofile/v1", token);
        using var getResponse = await _fx.PublicSiteApi.SendAsync(getRequest);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var profile = await ReadDataAsync<ConsumerProfileDto>(getResponse);
        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.NotEmpty(profile.ClientId);
        Assert.Equal(email, profile.Email);
        Assert.Equal(fullName, profile.FullName);

        const string updatedFullName = "Updated E2E Consumer Name";
        using var updateRequest = NewAuthorizedRequest(HttpMethod.Put, "/api/consumerprofile/v1", token);
        updateRequest.Content = JsonContent.Create(new { fullName = updatedFullName }, options: JsonDefaults.Options);
        using var updateResponse = await _fx.PublicSiteApi.SendAsync(updateRequest);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<ConsumerProfileDto>(updateResponse);
        Assert.Equal(updatedFullName, updated.FullName);
        // Id/ClientId/Email are identity fields, not touched by this update.
        Assert.Equal(profile.Id, updated.Id);
        Assert.Equal(profile.ClientId, updated.ClientId);
        Assert.Equal(profile.Email, updated.Email);

        using var getAgainRequest = NewAuthorizedRequest(HttpMethod.Get, "/api/consumerprofile/v1", token);
        using var getAgainResponse = await _fx.PublicSiteApi.SendAsync(getAgainRequest);
        Assert.Equal(HttpStatusCode.OK, getAgainResponse.StatusCode);
        var reloaded = await ReadDataAsync<ConsumerProfileDto>(getAgainResponse);
        Assert.Equal(updatedFullName, reloaded.FullName);
    }

    [Fact]
    public async Task UpdateMyConsumerProfile_with_blank_FullName_is_rejected()
    {
        using var request = NewAuthorizedRequest(HttpMethod.Put, "/api/consumerprofile/v1", _fx.ConsumerAccessToken);
        request.Content = JsonContent.Create(new { fullName = "   " }, options: JsonDefaults.Options);
        using var response = await _fx.PublicSiteApi.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetMyConsumerProfile_without_a_token_is_rejected()
    {
        using var response = await _fx.PublicSiteApi.GetAsync("/api/consumerprofile/v1");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private async Task<(string Email, string Token, string FullName)> RegisterAndLoginConsumerAsync()
    {
        var email = $"e2e-consumerprofile-{Guid.NewGuid():N}@example.com";
        const string password = "E2ePassw0rd!";
        const string fullName = "Profile E2E Consumer";

        await _fx.RegisterConsumerViaEmailVerificationAsync(email, password: password, fullName: fullName);

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/login")
        {
            Content = JsonContent.Create(new { email, password }, options: JsonDefaults.Options)
        };
        loginRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _fx.PartnerAccessToken);
        loginRequest.Headers.Add("X-Scope", "publicsite.auth.login");
        using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var token = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        return (email, token!.AccessToken, fullName);
    }

    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
        }
        return body.Data;
    }
}

internal sealed class ConsumerProfileDto
{
    public Guid Id { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
