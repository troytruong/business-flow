using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

// Gated by a consumer JWT (class-level [CmsPublicSiteAuthorize]) -- only PagesController is
// [AllowAnonymous] on the PublicSite surface.
[Collection("E2E")]
public sealed class NDISSupportCategoriesControllerTests
{
    private readonly E2EFixture _fx;

    public NDISSupportCategoriesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Listing_support_categories_without_a_consumer_token_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/ndissupportcategories/v1?pageSize=25");

        using var response = await _fx.PublicSiteApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Listing_support_categories_with_a_consumer_token_succeeds()
    {
        using var request = NewAuthorizedRequest(HttpMethod.Get, "/api/ndissupportcategories/v1?pageSize=25", _fx.ConsumerAccessToken);

        using var response = await _fx.PublicSiteApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<PublicCategoryDto>>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.True(body!.Success);
    }

    [Fact]
    public async Task Listing_support_categories_returns_an_empty_budget_type_for_an_unmapped_category()
    {
        // seed-e2e-support-category.sql's category (SupportCategoryNumber 5001, name "Assistive
        // Technology") is well outside the real 1-21 NDIS catalogue range NDISSupportBudgetTypeCategories
        // maps, so it's never budget-mapped -- both fields should come back empty rather than throw
        // or omit the property. A real category's SupportBudgetCode/SupportBudgetTypeName is covered
        // at the entity level by NDISSupportCatalogueImportProcessorTests, which imports the real XLSX.
        using var request = NewAuthorizedRequest(
            HttpMethod.Get, $"/api/ndissupportcategories/v1?pageSize=25&searchTerm={Uri.EscapeDataString("Assistive Technology")}", _fx.ConsumerAccessToken);

        using var response = await _fx.PublicSiteApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<PublicCategoryDto>>(JsonDefaults.Options);
        var seededCategory = body!.Data!.Items.Single(c => c.SupportCategoryNumber == 5001);
        Assert.Null(seededCategory.SupportBudgetCode);
        Assert.Equal(string.Empty, seededCategory.SupportBudgetTypeName);
    }
}

internal sealed class PublicCategoryDto
{
    public Guid Id { get; set; }
    public int SupportCategoryNumber { get; set; }
    public string? SupportBudgetCode { get; set; }
    public string SupportBudgetTypeName { get; set; } = string.Empty;
}
