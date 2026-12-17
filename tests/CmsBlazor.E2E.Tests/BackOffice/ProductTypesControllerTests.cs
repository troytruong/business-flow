using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// Product types, each sold in ONE unit (master data). What their products are paid in is NOT the
// type's: each variant is priced per currency (see ProductsControllerTests). Works on a type it
// creates itself; the seeded ESTIMATION and CREDIT types are only read.
[Collection("E2E")]
public sealed class ProductTypesControllerTests
{
    private readonly E2EFixture _fx;

    public ProductTypesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Product_type_round_trip_locks_its_unit_once_it_has_products()
    {
        using var listResponse = await SendAsync(HttpMethod.Get, "/api/producttypes/v1?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var types = (await PaginatedData<CatalogueProductTypeDto>.ReadAsync(listResponse)).Items;
        var estimation = Assert.Single(types, t => t.Code == "ESTIMATION");
        Assert.Equal("EACH", estimation.UnitTypeCode);
        Assert.True(estimation.HasProducts);
        var credit = Assert.Single(types, t => t.Code == "CREDIT");
        Assert.Equal("POINT", credit.UnitTypeCode);

        using var currenciesResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        var currencies = (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items;
        var aud = Assert.Single(currencies, c => c.Code == "AUD");
        using var unitsResponse = await SendAsync(HttpMethod.Get, "/api/unittypes/v1?pageSize=500");
        var units = (await PaginatedData<CatalogueUnitTypeDto>.ReadAsync(unitsResponse)).Items;
        var each = Assert.Single(units, u => u.Code == "EACH");
        var point = Assert.Single(units, u => u.Code == "POINT");

        var code = $"e2e_{Guid.NewGuid():N}"[..20];
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/producttypes/v1", new
        {
            code, name = "E2E Type", description = "Created by the E2E suite.", unitTypeId = each.Id
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<CatalogueProductTypeDto>(createResponse);
        Assert.Equal(code.ToUpperInvariant(), created.Code);
        Assert.Equal("EACH", created.UnitTypeCode);
        Assert.False(created.HasProducts);

        using var duplicateResponse = await SendAsync(HttpMethod.Post, "/api/producttypes/v1", new { code, name = "Duplicate", unitTypeId = each.Id });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);
        using var noUnitResponse = await SendAsync(HttpMethod.Post, "/api/producttypes/v1", new { code = code + "y", name = "No unit", unitTypeId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, noUnitResponse.StatusCode);

        // No products yet: the unit can still change.
        using var switchResponse = await SendAsync(HttpMethod.Put, $"/api/producttypes/v1/{created.Id}", new
        {
            name = "E2E Type", description = "Now per Point.", unitTypeId = point.Id, isActive = true
        });
        Assert.Equal(HttpStatusCode.OK, switchResponse.StatusCode);
        var switched = await ReadDataAsync<CatalogueProductTypeDto>(switchResponse);
        Assert.Equal("POINT", switched.UnitTypeCode);

        // Once a product uses it, its prices are amounts per that unit -- so it locks.
        using var productResponse = await SendAsync(HttpMethod.Post, "/api/products/v1", new
        {
            code = $"e2e-{Guid.NewGuid():N}"[..20],
            name = "E2E Product Of Type",
            productTypeId = created.Id,
            attributeIds = Array.Empty<Guid>(),
            variant = new { code = "STANDARD", name = "Standard", values = Array.Empty<object>(), prices = new[] { new { currencyId = aud.Id, amount = 3.00m } } }
        });
        Assert.Equal(HttpStatusCode.OK, productResponse.StatusCode);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/producttypes/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.True((await ReadDataAsync<CatalogueProductTypeDto>(getResponse)).HasProducts);

        using var unitLockedResponse = await SendAsync(HttpMethod.Put, $"/api/producttypes/v1/{created.Id}", new
        {
            name = "E2E Type", unitTypeId = each.Id, isActive = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, unitLockedResponse.StatusCode);

        // Other fields still change.
        using var renameResponse = await SendAsync(HttpMethod.Put, $"/api/producttypes/v1/{created.Id}", new
        {
            name = "E2E Type Renamed", unitTypeId = point.Id, isActive = false
        });
        Assert.Equal(HttpStatusCode.OK, renameResponse.StatusCode);
        var renamed = await ReadDataAsync<CatalogueProductTypeDto>(renameResponse);
        Assert.Equal("E2E Type Renamed", renamed.Name);
        Assert.False(renamed.IsActive);

        var unknown = Guid.NewGuid();
        using var unknownGet = await SendAsync(HttpMethod.Get, $"/api/producttypes/v1/{unknown}");
        Assert.Equal(HttpStatusCode.NotFound, unknownGet.StatusCode);
        using var unknownUpdate = await SendAsync(HttpMethod.Put, $"/api/producttypes/v1/{unknown}", new { name = "x", unitTypeId = each.Id, isActive = true });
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
