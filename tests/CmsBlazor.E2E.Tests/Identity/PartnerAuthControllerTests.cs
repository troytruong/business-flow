using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;

namespace CmsBlazor.E2E.Tests.Identity;

// Identity.WebApi is token issuance only -- no CRUD. Its own controllers (unlike BackOffice/
// PublicSite.WebApi) do not use the {data,errorCode,success,message} envelope.
[Collection("E2E")]
public sealed class PartnerAuthControllerTests
{
    private readonly E2EFixture _fx;

    public PartnerAuthControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Partner_token_endpoint_issues_a_bearer_token_for_a_valid_partner()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/partner/token")
        {
            Content = JsonContent.Create(new { partnerId = TestConfig.PartnerId, partnerSignature = TestConfig.PartnerSignature }, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Public-Key", TestConfig.PartnerPublicKeyOneLine);

        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PartnerTokenResponse>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.Contains("backoffice.auth.login", body.Scope);
    }

    [Fact]
    public async Task Partner_token_endpoint_rejects_a_wrong_signature()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/partner/token")
        {
            Content = JsonContent.Create(new { partnerId = TestConfig.PartnerId, partnerSignature = "not-the-real-signature" }, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Public-Key", TestConfig.PartnerPublicKeyOneLine);

        using var response = await _fx.IdentityApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
