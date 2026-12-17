using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// No recurring jobs are registered anywhere in this app (jobs are enqueued on-demand via
// IBackgroundJobClient.Enqueue<T>, never AddRecurringJob -- see the hangfire-background-jobs skill), so
// trigger/remove/requeue/delete are exercised against a deliberately nonexistent id -- that's a
// real round trip through the handler's NotFound path, not a skipped case. GetOverview/
// GetRecurringJobs/GetJobs are exercised for their success shape instead of asserting on any
// specific job's presence, to avoid coupling to Hangfire's exact processing timing.
[Collection("E2E")]
public sealed class HangFireControllerTests
{
    private readonly E2EFixture _fx;

    public HangFireControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task GetOverview_returns_a_successful_envelope()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/hangfire/v1/overview");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.True(body!.Success);
    }

    [Fact]
    public async Task GetRecurringJobs_returns_a_successful_envelope()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/hangfire/v1/recurring-jobs");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.True(body!.Success);
    }

    [Fact]
    public async Task GetJobs_returns_a_successful_envelope_and_rejects_invalid_paging()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/hangfire/v1/jobs?state=Succeeded&from=0&count=20");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(JsonDefaults.Options);
        Assert.NotNull(body);
        Assert.True(body!.Success);

        using var invalidResponse = await SendAsync(HttpMethod.Get, "/api/hangfire/v1/jobs?state=Succeeded&from=-1&count=20");
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
    }

    [Fact]
    public async Task TriggerRecurringJob_for_an_unknown_id_returns_not_found()
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/hangfire/v1/recurring-jobs/e2e-nonexistent-recurring-job/trigger");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RemoveRecurringJob_for_an_unknown_id_returns_not_found()
    {
        using var response = await SendAsync(HttpMethod.Delete, "/api/hangfire/v1/recurring-jobs/e2e-nonexistent-recurring-job");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Hangfire.PostgreSql's job ids are numeric (auto-incrementing bigint under the hood, exposed
    // as a string) -- GetJobData parses the id with Convert.ToInt64, so a non-numeric id throws
    // before it ever reaches "not found" logic. 999999999 is a validly-formatted id just never
    // going to be assigned in a single test run's fresh, empty Postgres instance.
    [Fact]
    public async Task RequeueJob_for_an_unknown_id_returns_not_found()
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/hangfire/v1/jobs/999999999/requeue");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteJob_for_an_unknown_id_returns_not_found()
    {
        using var response = await SendAsync(HttpMethod.Delete, "/api/hangfire/v1/jobs/999999999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string path)
    {
        var request = NewAuthorizedRequest(method, path, _fx.AdminAccessToken);
        return _fx.BackOfficeApi.SendAsync(request);
    }
}
