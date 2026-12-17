using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class PagesControllerTests
{
    private readonly E2EFixture _fx;

    public PagesControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Page_create_get_update_delete_round_trip_succeeds()
    {
        // Unique per run -- Slug is derived from Title and is unique-constrained, so a fixed
        // literal title collides with whatever a previous run (or a manual repro) left behind.
        var title = UniqueTitle("E2E Page");
        var content = new string('C', 60);

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/pages/v1", new { title, content, status = "Draft" });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<PageDto>(createResponse);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Draft", created.Status);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/pages/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await ReadDataAsync<PageDto>(getResponse);
        Assert.Equal(title, fetched.Title);

        var updatedTitle = UniqueTitle("E2E Page Updated");
        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/pages/v1/{created.Id}", new { title = updatedTitle, content, status = "Published" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<PageDto>(updateResponse);
        Assert.Equal(updatedTitle, updated.Title);
        Assert.Equal("Published", updated.Status);

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/pages/v1/{created.Id}");
        Assert.True(deleteResponse.IsSuccessStatusCode);

        using var getAfterDelete = await SendAsync(HttpMethod.Get, $"/api/pages/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    public async Task Page_create_with_title_shorter_than_50_characters_is_rejected()
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/pages/v1", new { title = "too short", content = new string('C', 60), status = "Draft" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_pages_returns_a_paginated_envelope()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/pages/v1?pageSize=25");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<PageDto>>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.True(body!.Success);
        Assert.NotNull(body.Data);
    }

    private static string UniqueTitle(string label) => $"{label} {Guid.NewGuid():N}".PadRight(60, 'x');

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

internal sealed class PageDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
