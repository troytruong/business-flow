using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

[Collection("E2E")]
public sealed class NDISSupportItemsControllerTests
{
    private readonly E2EFixture _fx;

    public NDISSupportItemsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Support_items_for_a_category_are_visible_to_an_authenticated_consumer_after_the_admin_publishes_them()
    {
        // Set up via BackOffice.WebApi (the admin side), then read the exact same rows back
        // through PublicSite.WebApi as a consumer would -- this is the actual publish/consume
        // relationship these two APIs exist to model.
        var categoryNumber = Random.Shared.Next(100_000, 999_999);
        using var categoryResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportcategories/v1", new
        {
            supportCategoryNumber = categoryNumber,
            supportCategoryName = "E2E PublicSite Category",
            supportCategoryNamePace = "E2E PublicSite Category"
        });
        Assert.Equal(HttpStatusCode.OK, categoryResponse.StatusCode);
        var category = await ReadDataAsync<IdDto>(categoryResponse);

        var groupNumber = $"EP{Random.Shared.Next(1000, 9999)}";
        using var groupResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndisregistrationgroups/v1", new
        {
            registrationGroupNumber = groupNumber,
            registrationGroupName = "E2E PublicSite Group"
        });
        Assert.Equal(HttpStatusCode.OK, groupResponse.StatusCode);
        var group = await ReadDataAsync<IdDto>(groupResponse);

        var itemNumber = $"E2E_PS_{Random.Shared.Next(100000, 999999)}";
        using var itemResponse = await SendAdminAsync(HttpMethod.Post, "/api/ndissupportitems/v1", new
        {
            supportItemNumber = itemNumber,
            supportItemName = "E2E PublicSite Item",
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

        try
        {
            using var consumerRequest = NewAuthorizedRequest(HttpMethod.Get, $"/api/ndissupportitems/v1/category/{categoryNumber}?pageSize=25", _fx.ConsumerAccessToken);
            using var consumerResponse = await _fx.PublicSiteApi.SendAsync(consumerRequest);

            Assert.Equal(HttpStatusCode.OK, consumerResponse.StatusCode);
            var body = await consumerResponse.Content.ReadFromJsonAsync<PaginatedApiResponse<PublicNDISSupportItemDto>>(JsonDefaults.Options);
            Assert.NotNull(body);
            Assert.Contains(body!.Data!.Items, i => i.SupportItemNumber == itemNumber);
        }
        finally
        {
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

internal sealed class PublicNDISSupportItemDto
{
    public Guid Id { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
}
