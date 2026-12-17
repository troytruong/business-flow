using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class NDISSupportCategoriesControllerTests
{
    private readonly E2EFixture _fx;

    public NDISSupportCategoriesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Support_category_create_get_update_and_delete_round_trip_succeeds()
    {
        var categoryNumber = Random.Shared.Next(100_000, 999_999);

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/ndissupportcategories/v1", new
        {
            supportCategoryNumber = categoryNumber,
            supportCategoryName = "E2E Category",
            supportCategoryNamePace = "E2E Category"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var category = await ReadDataAsync<NDISSupportCategoryDto>(createResponse);
        Assert.Equal(categoryNumber, category.SupportCategoryNumber);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/ndissupportcategories/v1/{category.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await ReadDataAsync<NDISSupportCategoryDto>(getResponse);
        Assert.Equal(categoryNumber, fetched.SupportCategoryNumber);

        var updatedName = "E2E Updated Category";
        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/ndissupportcategories/v1/{category.Id}", new
        {
            supportCategoryNumber = categoryNumber,
            supportCategoryName = updatedName,
            supportCategoryNamePace = updatedName
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<NDISSupportCategoryDto>(updateResponse);
        Assert.Equal(updatedName, updated.SupportCategoryName);

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/ndissupportcategories/v1/{category.Id}");
        Assert.True(deleteResponse.IsSuccessStatusCode);
    }

    // Backed by tests/E2ESeedData/seed-e2e-support-category.sql (seeded once in E2EFixture, not
    // created here) -- see .claude/skills/e2e-endpoint-test.
    [Fact]
    public async Task Listing_support_categories_with_a_search_term_returns_the_seeded_category()
    {
        using var response = await SendAsync(HttpMethod.Get, $"/api/ndissupportcategories/v1?searchTerm={Uri.EscapeDataString("Assistive Technology")}&pageSize=25");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await ReadPaginatedDataAsync<NDISSupportCategoryDto>(response);
        var seededCategory = Assert.Single(items.Items, c => c.SupportCategoryNumber == 5001);

        // 5001 is well outside the real 1-21 NDIS catalogue range NDISSupportBudgetTypeCategories
        // maps, so it's never budget-mapped -- both fields should come back empty rather than
        // throw or omit the property. A real category's SupportBudgetCode/SupportBudgetTypeName
        // is covered at the entity level by NDISSupportCatalogueImportProcessorTests, which
        // imports the real XLSX.
        Assert.Null(seededCategory.SupportBudgetCode);
        Assert.Equal(string.Empty, seededCategory.SupportBudgetTypeName);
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

    private static async Task<PaginatedData<T>> ReadPaginatedDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
        }
        return body.Data;
    }
}

internal sealed class NDISSupportCategoryDto
{
    public Guid Id { get; set; }
    public int SupportCategoryNumber { get; set; }
    public string SupportCategoryName { get; set; } = string.Empty;
    public string? SupportBudgetCode { get; set; }
    public string SupportBudgetTypeName { get; set; } = string.Empty;
}
