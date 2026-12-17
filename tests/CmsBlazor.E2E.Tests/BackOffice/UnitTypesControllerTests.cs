using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// The unit-type master list. Choosing a product type's unit is covered in ProductTypesControllerTests.
[Collection("E2E")]
public sealed class UnitTypesControllerTests
{
    private readonly E2EFixture _fx;

    public UnitTypesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Unit_type_round_trip_creates_lists_and_updates()
    {
        var code = $"e2e_{Guid.NewGuid():N}"[..20];

        // The seeded units are there.
        using var seededResponse = await SendAsync(HttpMethod.Get, "/api/unittypes/v1?pageSize=500");
        var seeded = (await PaginatedData<CatalogueUnitTypeDto>.ReadAsync(seededResponse)).Items;
        Assert.Contains(seeded, u => u.Code == "EACH");
        Assert.Contains(seeded, u => u.Code == "POINT");
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/unittypes/v1", new { code, name = "E2E Hour" });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<CatalogueUnitTypeDto>(createResponse);
        Assert.Equal(code.ToUpperInvariant(), created.Code);
        Assert.True(created.IsActive);

        using var duplicateResponse = await SendAsync(HttpMethod.Post, "/api/unittypes/v1", new { code, name = "Duplicate" });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);
        using var badCodeResponse = await SendAsync(HttpMethod.Post, "/api/unittypes/v1", new { code = "has space", name = "Bad" });
        Assert.Equal(HttpStatusCode.BadRequest, badCodeResponse.StatusCode);

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/unittypes/v1?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Contains((await PaginatedData<CatalogueUnitTypeDto>.ReadAsync(listResponse)).Items, a => a.Id == created.Id);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/unittypes/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/unittypes/v1/{created.Id}", new { name = "E2E Hour Renamed", isActive = false });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<CatalogueUnitTypeDto>(updateResponse);
        Assert.Equal("E2E Hour Renamed", updated.Name);
        Assert.False(updated.IsActive);
        Assert.Equal(created.Code, updated.Code);

        var unknown = Guid.NewGuid();
        using var unknownGet = await SendAsync(HttpMethod.Get, $"/api/unittypes/v1/{unknown}");
        Assert.Equal(HttpStatusCode.NotFound, unknownGet.StatusCode);
        using var unknownUpdate = await SendAsync(HttpMethod.Put, $"/api/unittypes/v1/{unknown}", new { name = "x", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, unknownUpdate.StatusCode);
    }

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
