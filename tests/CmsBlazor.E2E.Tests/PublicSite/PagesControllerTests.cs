using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;

namespace CmsBlazor.E2E.Tests.PublicSite;

// The one PublicSite controller that really is [AllowAnonymous].
[Collection("E2E")]
public sealed class PagesControllerTests
{
    private readonly E2EFixture _fx;

    public PagesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Listing_pages_requires_no_authentication_at_all()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/pages/v1?pageSize=25");
        // Deliberately no Authorization header -- this must succeed anonymously.

        using var response = await _fx.PublicSiteApi.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<PublicPageDto>>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.True(body!.Success);
    }

    [Fact]
    public async Task Getting_a_nonexistent_page_by_id_returns_not_found()
    {
        using var response = await _fx.PublicSiteApi.GetAsync($"/api/pages/v1/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

internal sealed class PublicPageDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
}
