using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.PublicSite;

// A consumer reads their OWN credits -- there is no id to ask for anybody else's.
[Collection("E2E")]
public sealed class CreditsControllerTests
{
    private readonly E2EFixture _fx;

    public CreditsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Mine_returns_the_callers_balance_and_ledger_and_zero_before_any_deposit()
    {
        var (_, _, fundedToken) = await _fx.RegisterAndLoginConsumerAsync(credits: 25m);

        using var creditResponse = await SendAsync(fundedToken, "/api/credits/v1/mine");
        Assert.Equal(HttpStatusCode.OK, creditResponse.StatusCode);
        var credit = await ReadDataAsync<MyCreditDto>(creditResponse);
        Assert.Equal(25m, credit.Balance);
        Assert.Equal(0m, credit.Reserved);
        Assert.Equal(25m, credit.Available);

        using var historyResponse = await SendAsync(fundedToken, "/api/credits/v1/mine/history?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        var incoming = Assert.Single((await PaginatedData<MyCreditHistoryDto>.ReadAsync(historyResponse)).Items);
        Assert.Equal("Incoming", incoming.TransactionType);
        Assert.Equal(25m, incoming.Amount);
        Assert.Equal(25m, incoming.BalanceAfter);
        // The credit sale that paid it in -- every credit movement is a transaction's.
        Assert.NotEqual(Guid.Empty, incoming.TransactionId);

        // Never credited: zeros and an empty ledger, not an error.
        var (_, _, unfundedToken) = await _fx.RegisterAndLoginConsumerAsync();
        using var emptyResponse = await SendAsync(unfundedToken, "/api/credits/v1/mine");
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        Assert.Equal(0m, (await ReadDataAsync<MyCreditDto>(emptyResponse)).Balance);
        using var emptyHistoryResponse = await SendAsync(unfundedToken, "/api/credits/v1/mine/history?pageSize=500");
        Assert.Empty((await PaginatedData<MyCreditHistoryDto>.ReadAsync(emptyHistoryResponse)).Items);

        // Consumers only -- no token, no credits.
        using var anonymousResponse = await _fx.PublicSiteApi.GetAsync("/api/credits/v1/mine");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
    }

    // A consumer buys credits with their own payment method: the platform seller's funds are held,
    // and nothing is credited until an admin confirms the payment and completes it.
    [Fact]
    public async Task Purchase_stays_pending_until_an_admin_completes_it_then_credits_the_points()
    {
        var (consumerId, _, token) = await _fx.RegisterAndLoginConsumerAsync();
        var (_, _, otherToken) = await _fx.RegisterAndLoginConsumerAsync();
        var methodId = await CreateMyMethodAsync(token);
        var otherMethodId = await CreateMyMethodAsync(otherToken);

        using var offerResponse = await SendAsync(token, "/api/products/v1/credit");
        var offer = await ReadDataAsync<CreditOfferDto>(offerResponse);
        var variant = offer.Variants[0];
        var price = Assert.Single(variant.Prices, p => p.CurrencyCode == "AUD");

        using var purchaseResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new
        {
            paymentMethodId = methodId, variantId = variant.VariantId, currencyCode = "AUD", points = 15m
        });
        Assert.Equal(HttpStatusCode.OK, purchaseResponse.StatusCode);
        var purchase = await ReadDataAsync<CreditPurchaseDto>(purchaseResponse);
        Assert.Equal("Pending", purchase.Status);
        Assert.Equal(15m, purchase.Points);
        Assert.Equal(price.UnitPrice, purchase.UnitPrice);
        Assert.Equal(15m * price.UnitPrice, purchase.Amount);
        Assert.Equal("AUD", purchase.CurrencyCode);
        Assert.Equal(methodId, purchase.PaymentMethodId);

        // Pending: nothing credited yet, but the purchase is listed.
        using var pendingCreditResponse = await SendAsync(token, "/api/credits/v1/mine");
        Assert.Equal(0m, (await ReadDataAsync<MyCreditDto>(pendingCreditResponse)).Balance);
        using var purchasesResponse = await SendAsync(token, "/api/credits/v1/mine/purchases?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, purchasesResponse.StatusCode);
        Assert.Equal("Pending", Assert.Single((await PaginatedData<CreditPurchaseDto>.ReadAsync(purchasesResponse)).Items, p => p.Id == purchase.Id).Status);

        // As an admin sees it: bought with the consumer's own money -- from outside the system, so no
        // From party and no budget involved -- paid by the consumer.
        using var transactionResponse = await SendAdminAsync(HttpMethod.Get, $"/api/transactions/v1/{purchase.Id}");
        Assert.Equal(HttpStatusCode.OK, transactionResponse.StatusCode);
        var transaction = await ReadDataAsync<PurchaseTransactionDto>(transactionResponse);
        Assert.Null(transaction.FromPartyType);
        Assert.Equal(consumerId, transaction.ToPartyId);
        Assert.Equal("Consumer", transaction.PayerType);
        Assert.Equal(consumerId, transaction.PayerId);
        Assert.Equal("CreditCard", transaction.PaymentType);
        Assert.Equal(methodId, transaction.PaymentMethodId);

        using var completeResponse = await SendAdminAsync(HttpMethod.Put, $"/api/transactions/v1/{purchase.Id}/status", new { status = "Completed" });
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        // Completed: the POINTS arrive -- one credit each, whatever was paid for them.
        using var creditResponse = await SendAsync(token, "/api/credits/v1/mine");
        Assert.Equal(15m, (await ReadDataAsync<MyCreditDto>(creditResponse)).Balance);
        using var completedResponse = await SendAsync(token, "/api/credits/v1/mine/purchases?pageSize=500");
        Assert.Equal("Completed", Assert.Single((await PaginatedData<CreditPurchaseDto>.ReadAsync(completedResponse)).Items, p => p.Id == purchase.Id).Status);

        // Refused: not a whole positive number of points, no currency or one it isn't priced in (never
        // credits), somebody else's method, a variant not on sale.
        using var zeroResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new { paymentMethodId = methodId, currencyCode = "AUD", points = 0m });
        Assert.Equal(HttpStatusCode.BadRequest, zeroResponse.StatusCode);
        using var fractionResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new { paymentMethodId = methodId, currencyCode = "AUD", points = 1.5m });
        Assert.Equal(HttpStatusCode.BadRequest, fractionResponse.StatusCode);
        using var noCurrencyResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new { paymentMethodId = methodId, points = 5m });
        Assert.Equal(HttpStatusCode.BadRequest, noCurrencyResponse.StatusCode);
        using var creditsResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new { paymentMethodId = methodId, currencyCode = "CREDIT", points = 5m });
        Assert.Equal(HttpStatusCode.BadRequest, creditsResponse.StatusCode);
        using var othersMethodResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new { paymentMethodId = otherMethodId, currencyCode = "AUD", points = 5m });
        Assert.Equal(HttpStatusCode.NotFound, othersMethodResponse.StatusCode);
        using var unknownVariantResponse = await SendAsync(token, HttpMethod.Post, "/api/credits/v1/purchase", new
        {
            paymentMethodId = methodId, variantId = Guid.NewGuid(), currencyCode = "AUD", points = 5m
        });
        Assert.Equal(HttpStatusCode.BadRequest, unknownVariantResponse.StatusCode);

        using var anonymousResponse = await _fx.PublicSiteApi.PostAsJsonAsync("/api/credits/v1/purchase", new { paymentMethodId = methodId, points = 5m });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        using var anonymousPurchasesResponse = await _fx.PublicSiteApi.GetAsync("/api/credits/v1/mine/purchases?pageSize=500");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousPurchasesResponse.StatusCode);
    }

    private async Task<Guid> CreateMyMethodAsync(string token)
    {
        using var response = await SendAsync(token, HttpMethod.Post, "/api/paymentmethods/v1", new { paymentType = "CreditCard", displayName = "E2E Card" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadDataAsync<MyPaymentMethodDto>(response)).Id;
    }

    private Task<HttpResponseMessage> SendAsync(string token, string path)
        => _fx.PublicSiteApi.SendAsync(NewAuthorizedRequest(HttpMethod.Get, path, token));

    private Task<HttpResponseMessage> SendAsync(string token, HttpMethod method, string path, object body)
    {
        var request = NewAuthorizedRequest(method, path, token);
        request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        return _fx.PublicSiteApi.SendAsync(request);
    }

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

internal sealed class MyCreditDto
{
    public decimal Balance { get; set; }
    public decimal Reserved { get; set; }
    public decimal Available { get; set; }
}

internal sealed class MyCreditHistoryDto
{
    public Guid TransactionId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
}

internal sealed class CreditPurchaseDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid? PaymentMethodId { get; set; }
}

internal sealed class PurchaseTransactionDto
{
    public string? FromPartyType { get; set; }
    public Guid? ToPartyId { get; set; }
    public string? PayerType { get; set; }
    public Guid? PayerId { get; set; }
    public string? PaymentType { get; set; }
    public Guid? PaymentMethodId { get; set; }
}
