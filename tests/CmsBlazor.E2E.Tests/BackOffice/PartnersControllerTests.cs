using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class PartnersControllerTests
{
    private readonly E2EFixture _fx;

    public PartnersControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Partner_create_reveals_a_signature_but_list_and_get_never_do()
    {
        var partnerId = $"e2e-partner-{Guid.NewGuid():N}";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/partners/v1", new
        {
            partnerId,
            partnerSecret = "e2e-throwaway-secret",
            name = "E2E throwaway partner",
            scopes = "publicsite.auth.login"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<PartnerCredentialDto>(createResponse);
        Assert.False(string.IsNullOrWhiteSpace(created.PartnerSignature));

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/partners/v1/{partnerId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("partnerSignature", getBody, StringComparison.OrdinalIgnoreCase);

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/partners/v1?pageSize=25");
        var listBody = await listResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(created.PartnerSignature, listBody);

        using var rotateResponse = await SendAsync(HttpMethod.Post, $"/api/partners/v1/{partnerId}/rotate", new { partnerSecret = "e2e-rotated-secret" });
        Assert.Equal(HttpStatusCode.OK, rotateResponse.StatusCode);
        var rotated = await ReadDataAsync<PartnerCredentialDto>(rotateResponse);
        Assert.NotEqual(created.PartnerSignature, rotated.PartnerSignature);

        using var statusResponse = await SendAsync(HttpMethod.Post, $"/api/partners/v1/{partnerId}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/partners/v1/{partnerId}");
        Assert.True(deleteResponse.IsSuccessStatusCode);
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, _fx.AdminAccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.BackOfficeApi.SendAsync(request);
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

internal sealed class PartnerCredentialDto
{
    public string PartnerId { get; set; } = string.Empty;
    public string PartnerSignature { get; set; } = string.Empty;
}
