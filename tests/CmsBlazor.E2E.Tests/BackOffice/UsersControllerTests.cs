using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class UsersControllerTests
{
    private readonly E2EFixture _fx;

    public UsersControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Create_user_with_a_real_role_appears_in_get_and_list_and_can_be_updated_and_deleted()
    {
        var email = $"e2e-user-{Guid.NewGuid():N}@example.com";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/users/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Test User",
            password = "E2ePassw0rd!",
            roles = new[] { "Editor" }
        });

        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<UserDto>(createResponse);
        Assert.Equal(email, created.Email);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/users/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await ReadDataAsync<UserDto>(getResponse);
        Assert.Contains("Editor", fetched.Roles);

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/users/v1?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadPaginatedDataAsync<UserDto>(listResponse);
        Assert.Contains(list.Items, u => u.Id == created.Id);

        const string updatedFullName = "E2E Updated User";
        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/users/v1/{created.Id}", new
        {
            fullName = updatedFullName,
            email
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<UserDto>(updateResponse);
        Assert.Equal(updatedFullName, updated.FullName);

        using var assignResponse = await SendAsync(HttpMethod.Post, $"/api/users/v1/{created.Id}/roles", new { role = "Author" });
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);
        var withAssignedRole = await ReadDataAsync<UserDto>(assignResponse);
        Assert.Contains("Author", withAssignedRole.Roles);
        Assert.Contains("Editor", withAssignedRole.Roles);

        using var removeResponse = await SendAsync(HttpMethod.Delete, $"/api/users/v1/{created.Id}/roles/Author");
        Assert.Equal(HttpStatusCode.OK, removeResponse.StatusCode);
        var withRoleRemoved = await ReadDataAsync<UserDto>(removeResponse);
        Assert.DoesNotContain("Author", withRoleRemoved.Roles);

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/users/v1/{created.Id}");
        Assert.True(deleteResponse.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Create_user_with_an_unknown_role_is_rejected()
    {
        var email = $"e2e-user-{Guid.NewGuid():N}@example.com";

        using var response = await SendAsync(HttpMethod.Post, "/api/users/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Test User",
            password = "E2ePassw0rd!",
            roles = new[] { "NotARealRole" }
        });

        Assert.False(response.IsSuccessStatusCode);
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

internal sealed class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
}
