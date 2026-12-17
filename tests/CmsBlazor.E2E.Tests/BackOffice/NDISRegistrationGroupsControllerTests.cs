using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class NDISRegistrationGroupsControllerTests
{
    private readonly E2EFixture _fx;

    public NDISRegistrationGroupsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Registration_group_create_get_list_update_and_delete_round_trip_succeeds()
    {
        var groupNumber = $"E2E{Random.Shared.Next(1000, 9999)}";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/ndisregistrationgroups/v1", new
        {
            registrationGroupNumber = groupNumber,
            registrationGroupName = "E2E Registration Group"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var group = await ReadDataAsync<NDISRegistrationGroupDto>(createResponse);
        Assert.Equal(groupNumber, group.RegistrationGroupNumber);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/ndisregistrationgroups/v1/{group.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/ndisregistrationgroups/v1?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadPaginatedDataAsync<NDISRegistrationGroupDto>(listResponse);
        Assert.Contains(list.Items, g => g.Id == group.Id);

        var updatedName = "E2E Updated Registration Group";
        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/ndisregistrationgroups/v1/{group.Id}", new
        {
            registrationGroupNumber = groupNumber,
            registrationGroupName = updatedName
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<NDISRegistrationGroupDto>(updateResponse);
        Assert.Equal(updatedName, updated.RegistrationGroupName);

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/ndisregistrationgroups/v1/{group.Id}");
        Assert.True(deleteResponse.IsSuccessStatusCode);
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

internal sealed class NDISRegistrationGroupDto
{
    public Guid Id { get; set; }
    public string RegistrationGroupNumber { get; set; } = string.Empty;
    public string RegistrationGroupName { get; set; } = string.Empty;
}
