using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

[Collection("E2E")]
public sealed class NDISSupportItemPricesControllerTests
{
    private readonly E2EFixture _fx;

    public NDISSupportItemPricesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Support_item_prices_for_an_item_are_visible_to_an_authenticated_consumer_after_the_admin_publishes_them()
    {
        // Set up via BackOffice.WebApi (the admin side), then read the exact same row back
        // through PublicSite.WebApi as a consumer would -- mirrors NDISSupportItemsControllerTests'
        // publish/consume relationship.
        var categoryNumber = Random.Shared.Next(100_000, 999_999);
        using var categoryResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportcategories/v1", new
        {
            supportCategoryNumber = categoryNumber,
            supportCategoryName = "E2E PublicSite Price Category",
            supportCategoryNamePace = "E2E PublicSite Price Category"
        });
        Assert.Equal(HttpStatusCode.OK, categoryResponse.StatusCode);
        var category = await ReadDataAsync<IdDto>(categoryResponse);

        var groupNumber = $"EP{Random.Shared.Next(1000, 9999)}";
        using var groupResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndisregistrationgroups/v1", new
        {
            registrationGroupNumber = groupNumber,
            registrationGroupName = "E2E PublicSite Price Group"
        });
        Assert.Equal(HttpStatusCode.OK, groupResponse.StatusCode);
        var group = await ReadDataAsync<IdDto>(groupResponse);

        var itemNumber = $"E2E_PSP_{Random.Shared.Next(100000, 999999)}";
        using var itemResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportitems/v1", new
        {
            supportItemNumber = itemNumber,
            supportItemName = "E2E PublicSite Price Item",
            ndisRegistrationGroupId = group.Id,
            ndisSupportCategoryId = category.Id,
            unit = "H",
            requiresQuote = false,
            startDate = "2024-07-01T00:00:00Z",
            endDate = "2025-06-30T00:00:00Z",
            type = "Standard",
            catalogueStatus = "Current"
        });
        Assert.Equal(HttpStatusCode.OK, itemResponse.StatusCode);
        var item = await ReadDataAsync<IdDto>(itemResponse);

        using var priceResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportitemprices/v1", new
        {
            ndisSupportItemId = item.Id,
            jurisdiction = "NSW",
            priceLimit = 123.45m
        });
        Assert.Equal(HttpStatusCode.OK, priceResponse.StatusCode);
        var price = await ReadDataAsync<IdDto>(priceResponse);

        try
        {
            using var consumerRequest = NewAuthorizedRequest(HttpMethod.Get, $"/api/ndissupportitemprices/v1/item/{itemNumber}?pageSize=25", _fx.ConsumerAccessToken);
            using var consumerResponse = await _fx.PublicSiteApi.SendAsync(consumerRequest);

            Assert.Equal(HttpStatusCode.OK, consumerResponse.StatusCode);
            var body = await consumerResponse.Content.ReadFromJsonAsync<PaginatedApiResponse<PublicNDISSupportItemPriceDto>>(JsonDefaults.Options);
            Assert.NotNull(body);
            Assert.Contains(body!.Data!.Items, p => p.Id == price.Id && p.PriceLimit == 123.45m);
        }
        finally
        {
            await SendAdminAsync(HttpMethod.Delete, $"/api/ndissupportitemprices/v1/{price.Id}");
            await SendAdminAsync(HttpMethod.Delete, $"/api/ndissupportitems/v1/{item.Id}");
            await SendAdminAsync(HttpMethod.Delete, $"/api/ndisregistrationgroups/v1/{group.Id}");
            await SendAdminAsync(HttpMethod.Delete, $"/api/ndissupportcategories/v1/{category.Id}");
        }
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private Task<HttpResponseMessage> SendAdminAsync(HttpMethod method, string path, object? body = null)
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

internal sealed class PublicNDISSupportItemPriceDto
{
    public Guid Id { get; set; }
    public decimal? PriceLimit { get; set; }
}
