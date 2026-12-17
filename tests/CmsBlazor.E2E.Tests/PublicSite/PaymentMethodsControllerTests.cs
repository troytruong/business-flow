using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

// A consumer manages their OWN payment methods -- there is no owner to name, so nobody can list or
// delete anybody else's.
[Collection("E2E")]
public sealed class PaymentMethodsControllerTests
{
    private readonly E2EFixture _fx;

    public PaymentMethodsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Consumer_adds_lists_and_removes_only_their_own_payment_methods()
    {
        var (_, _, token) = await _fx.RegisterAndLoginConsumerAsync();
        var (_, _, otherToken) = await _fx.RegisterAndLoginConsumerAsync();

        using var emptyResponse = await SendAsync(token, HttpMethod.Get, "/api/paymentmethods/v1?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        Assert.Empty((await PaginatedData<MyPaymentMethodDto>.ReadAsync(emptyResponse)).Items);

        using var createResponse = await SendAsync(token, HttpMethod.Post, "/api/paymentmethods/v1", new
        {
            paymentType = "CreditCard", displayName = "E2E Visa 4242"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<MyPaymentMethodDto>(createResponse);
        Assert.Equal("CreditCard", created.PaymentType);
        Assert.Equal("Active", created.Status);
        Assert.Equal("E2E Visa 4242", created.DisplayName);

        // Credits can't pay for credits, "Budget" is an admin's budget (never a method), and a label is
        // required.
        using var creditPointResponse = await SendAsync(token, HttpMethod.Post, "/api/paymentmethods/v1", new { paymentType = "CreditPoint", displayName = "Points" });
        Assert.Equal(HttpStatusCode.BadRequest, creditPointResponse.StatusCode);
        using var fundResponse = await SendAsync(token, HttpMethod.Post, "/api/paymentmethods/v1", new { paymentType = "Budget", displayName = "Budget" });
        Assert.Equal(HttpStatusCode.BadRequest, fundResponse.StatusCode);
        using var noLabelResponse = await SendAsync(token, HttpMethod.Post, "/api/paymentmethods/v1", new { paymentType = "Cash", displayName = " " });
        Assert.Equal(HttpStatusCode.BadRequest, noLabelResponse.StatusCode);

        // The request's annotations reject these before any handler runs -- a standard
        // ValidationProblemDetails, keyed by field.
        var fundProblem = await ApiProblem.ReadAsync(fundResponse);
        Assert.Equal(400, fundProblem.Status);
        Assert.Equal("One or more validation errors occurred.", fundProblem.Title);
        Assert.Equal(["Choose a card, cash or bank transfer."], fundProblem.Errors["PaymentType"]);
        Assert.Equal(["DisplayName is required."], (await ApiProblem.ReadAsync(noLabelResponse)).Errors["DisplayName"]);

        using var listResponse = await SendAsync(token, HttpMethod.Get, "/api/paymentmethods/v1?pageSize=500");
        var list = await PaginatedData<MyPaymentMethodDto>.ReadAsync(listResponse);
        Assert.Equal(created.Id, Assert.Single(list.Items).Id);
        Assert.Equal(1, list.TotalCount);
        using var noMatchResponse = await SendAsync(token, HttpMethod.Get, "/api/paymentmethods/v1?searchTerm=mastercard");
        var noMatch = await PaginatedData<MyPaymentMethodDto>.ReadAsync(noMatchResponse);
        Assert.Empty(noMatch.Items);
        Assert.Equal((1, 0), (noMatch.TotalCount, noMatch.TotalFilteredCount));

        // Somebody else sees none of it and can't remove it -- NotFound, not Forbidden.
        using var otherListResponse = await SendAsync(otherToken, HttpMethod.Get, "/api/paymentmethods/v1?pageSize=500");
        Assert.Empty((await PaginatedData<MyPaymentMethodDto>.ReadAsync(otherListResponse)).Items);
        using var otherDeleteResponse = await SendAsync(otherToken, HttpMethod.Delete, $"/api/paymentmethods/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, otherDeleteResponse.StatusCode);
        // A validation handler's refusal is keyed by its error code, its message also the title.
        var otherDeleteProblem = await ApiProblem.ReadAsync(otherDeleteResponse);
        Assert.Equal("Payment method not found.", otherDeleteProblem.Title);
        Assert.Equal(["Payment method not found."], otherDeleteProblem.Errors["NotFound"]);

        using var deleteResponse = await SendAsync(token, HttpMethod.Delete, $"/api/paymentmethods/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        using var afterDeleteResponse = await SendAsync(token, HttpMethod.Get, "/api/paymentmethods/v1?pageSize=500");
        Assert.Empty((await PaginatedData<MyPaymentMethodDto>.ReadAsync(afterDeleteResponse)).Items);
        using var deleteAgainResponse = await SendAsync(token, HttpMethod.Delete, $"/api/paymentmethods/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, deleteAgainResponse.StatusCode);

        using var anonymousResponse = await _fx.PublicSiteApi.GetAsync("/api/paymentmethods/v1?pageSize=500");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        Assert.Contains("Unauthorized", (await ApiProblem.ReadAsync(anonymousResponse)).Errors.Keys);
    }

    private Task<HttpResponseMessage> SendAsync(string token, HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.PublicSiteApi.SendAsync(request);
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

internal sealed class MyPaymentMethodDto
{
    public Guid Id { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}
