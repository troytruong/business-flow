using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class NDISSupportItemsControllerTests
{
    private readonly E2EFixture _fx;

    public NDISSupportItemsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Support_item_create_get_update_and_delete_round_trip_succeeds()
    {
        // A NDISSupportItem must attach to a NDISSupportCategory + NDISRegistrationGroup -- neither is the
        // controller under test here, so only their Ids are asserted on.
        var categoryNumber = Random.Shared.Next(100_000, 999_999);
        using var categoryResponse = await SendAsync(HttpMethod.Post, "/api/ndissupportcategories/v1", new
        {
            supportCategoryNumber = categoryNumber,
            supportCategoryName = "E2E Category",
            supportCategoryNamePace = "E2E Category"
        });
        var category = await ReadDataAsync<IdDto>(categoryResponse);

        var groupNumber = $"E2E{Random.Shared.Next(1000, 9999)}";
        using var groupResponse = await SendAsync(HttpMethod.Post, "/api/ndisregistrationgroups/v1", new
        {
            registrationGroupNumber = groupNumber,
            registrationGroupName = "E2E Registration Group"
        });
        var group = await ReadDataAsync<IdDto>(groupResponse);

        try
        {
            var itemNumber = $"E2E_{Random.Shared.Next(100000, 999999)}";
            using var itemResponse = await SendAsync(HttpMethod.Post, "/api/ndissupportitems/v1", new
            {
                supportItemNumber = itemNumber,
                supportItemName = "E2E Support Item",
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
            var item = await ReadDataAsync<NDISSupportItemDto>(itemResponse);
            Assert.Equal(itemNumber, item.SupportItemNumber);

            using var getResponse = await SendAsync(HttpMethod.Get, $"/api/ndissupportitems/v1/{item.Id}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

            var updatedName = "E2E Updated Support Item";
            using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/ndissupportitems/v1/{item.Id}", new
            {
                supportItemNumber = itemNumber,
                supportItemName = updatedName,
                ndisRegistrationGroupId = group.Id,
                ndisSupportCategoryId = category.Id,
                unit = "H",
                requiresQuote = false,
                startDate = "2024-07-01T00:00:00Z",
                endDate = "2025-06-30T00:00:00Z",
                type = "Standard",
                catalogueStatus = "Current"
            });
            Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
            var updated = await ReadDataAsync<NDISSupportItemDto>(updateResponse);
            Assert.Equal(updatedName, updated.SupportItemName);

            using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/ndissupportitems/v1/{item.Id}");
            Assert.True(deleteResponse.IsSuccessStatusCode);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/ndisregistrationgroups/v1/{group.Id}");
            await SendAsync(HttpMethod.Delete, $"/api/ndissupportcategories/v1/{category.Id}");
        }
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

internal sealed class NDISSupportItemDto
{
    public Guid Id { get; set; }
    public string SupportItemNumber { get; set; } = string.Empty;
    public string SupportItemName { get; set; } = string.Empty;
}
