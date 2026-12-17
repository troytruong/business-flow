using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// The payment currencies. Works on a currency it creates itself; the seeded ones (the internal CREDIT,
// AUD, USD) are only read -- except for the refusal to switch the internal one off.
[Collection("E2E")]
public sealed class CurrenciesControllerTests
{
    private readonly E2EFixture _fx;

    public CurrenciesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Currency_round_trip_keeps_exactly_one_internal_currency()
    {
        using var listResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var currencies = (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(listResponse)).Items;
        var internalCurrency = Assert.Single(currencies, c => c.IsInternal);
        Assert.Equal("CREDIT", internalCurrency.Code);
        Assert.Contains(currencies, c => c.Code == "AUD" && !c.IsInternal);

        // A page: by code unless asked otherwise; SearchTerm, the filters and the sort narrow and
        // order it, and TotalCount is still the whole list.
        Assert.Equal(currencies.Select(c => c.Code).Order(StringComparer.Ordinal), currencies.Select(c => c.Code));
        using var searchResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?searchTerm=aud");
        var search = await PaginatedData<CatalogueCurrencyDto>.ReadAsync(searchResponse);
        Assert.Equal("AUD", Assert.Single(search.Items).Code);
        Assert.Equal(1, search.TotalFilteredCount);
        Assert.Equal(currencies.Count, search.TotalCount);
        using var internalResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?isInternal=true");
        Assert.Equal("CREDIT", Assert.Single((await PaginatedData<CatalogueCurrencyDto>.ReadAsync(internalResponse)).Items).Code);
        using var descendingResponse = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500&sortByField=Code&sortDirection=Descending");
        Assert.Equal(currencies.Select(c => c.Code).Reverse(), (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(descendingResponse)).Items.Select(c => c.Code));

        // Codes are stored upper-cased.
        var code = $"e{Guid.NewGuid():N}"[..8];
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/currencies/v1", new
        {
            code,
            name = "E2E Dollar",
            symbol = "E$",
            decimalPlaces = 2
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<CatalogueCurrencyDto>(createResponse);
        Assert.Equal(code.ToUpperInvariant(), created.Code);
        Assert.False(created.IsInternal);
        Assert.True(created.IsActive);

        using var duplicateResponse = await SendAsync(HttpMethod.Post, "/api/currencies/v1", new { code, name = "Duplicate", decimalPlaces = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);

        // There is only ever one internal currency.
        using var secondInternalResponse = await SendAsync(HttpMethod.Post, "/api/currencies/v1", new
        {
            code = code + "i", name = "Second internal", decimalPlaces = 2, isInternal = true
        });
        Assert.Equal(HttpStatusCode.BadRequest, secondInternalResponse.StatusCode);

        // Prices are stored to 2 decimal places.
        using var tooPreciseResponse = await SendAsync(HttpMethod.Post, "/api/currencies/v1", new { code = code + "p", name = "Precise", decimalPlaces = 3 });
        Assert.Equal(HttpStatusCode.BadRequest, tooPreciseResponse.StatusCode);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/currencies/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(created.Code, (await ReadDataAsync<CatalogueCurrencyDto>(getResponse)).Code);

        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/currencies/v1/{created.Id}", new
        {
            name = "E2E Dollar Renamed", symbol = "E", decimalPlaces = 0, isActive = false
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<CatalogueCurrencyDto>(updateResponse);
        Assert.Equal("E2E Dollar Renamed", updated.Name);
        Assert.Equal(0, updated.DecimalPlaces);
        Assert.False(updated.IsActive);
        // The code never changes.
        Assert.Equal(created.Code, updated.Code);

        // Credits are what estimations are paid in -- the internal currency can't be switched off.
        using var deactivateInternalResponse = await SendAsync(HttpMethod.Put, $"/api/currencies/v1/{internalCurrency.Id}", new
        {
            name = internalCurrency.Name, symbol = internalCurrency.Symbol, decimalPlaces = internalCurrency.DecimalPlaces, isActive = false
        });
        Assert.Equal(HttpStatusCode.BadRequest, deactivateInternalResponse.StatusCode);

        var unknown = Guid.NewGuid();
        using var unknownGet = await SendAsync(HttpMethod.Get, $"/api/currencies/v1/{unknown}");
        Assert.Equal(HttpStatusCode.NotFound, unknownGet.StatusCode);
        using var unknownUpdate = await SendAsync(HttpMethod.Put, $"/api/currencies/v1/{unknown}", new { name = "x", decimalPlaces = 2, isActive = true });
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
