using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// Shared set-up for the campaign facts (BackOffice and PublicSite), all over HTTP. Campaign facts use
// their OWN funder -- an admin whose AUD budget they fund through the real deposit path -- and end
// their campaigns in a finally, so the bootstrap admin's budget and other tests' consumers are never
// touched. The engine never runs on a schedule in the suite (the fixture switches it off); facts drive
// it with POST /api/campaigns/v1/process.
internal sealed class CampaignScenario
{
    private readonly E2EFixture _fx;

    public CampaignScenario(E2EFixture fixture) => _fx = fixture;

    // A new Admin whose budget holds AUD, with `aud` deposited and confirmed by the seeded admin.
    public async Task<(Guid Id, string Token)> CreateFundedAdminAsync(decimal aud, string fullName = "E2E Campaign Funder")
    {
        var (id, token) = await _fx.CreateAndLoginBackOfficeUserAsync("Admin", fullName);
        using var addResponse = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "AUD" });
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        if (aud > 0)
        {
            using var methodResponse = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/payment-methods",
                new { paymentType = "BankTransfer", displayName = "E2E Campaign Account" });
            var method = await ReadDataAsync<PaymentMethodDto>(methodResponse);
            using var depositResponse = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/deposits",
                new { currencyCode = "AUD", amount = aud, paymentMethodId = method.Id });
            var deposit = await ReadDataAsync<TransactionDto>(depositResponse);
            using var completeResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Put, $"/api/transactions/v1/{deposit.Id}/status", new { status = "Completed" });
            Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        }

        return (id, token);
    }

    // A Draft in AUD that started a minute ago and runs for an hour.
    public async Task<CampaignDto> CreateCampaignAsync(string token, int? maxRedemptions = null)
    {
        using var response = await SendAsync(token, HttpMethod.Post, "/api/campaigns/v1", new
        {
            code = $"e2e-{Guid.NewGuid():N}"[..20],
            name = "E2E Campaign",
            description = "Created by the E2E suite.",
            currencyCode = "AUD",
            startsAt = DateTime.UtcNow.AddMinutes(-1),
            endsAt = DateTime.UtcNow.AddHours(1),
            maxRedemptions
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CampaignDto>(response);
    }

    public async Task<CampaignDto> AddRuleAsync(string token, Guid campaignId, object rule)
    {
        using var response = await SendAsync(token, HttpMethod.Post, $"/api/campaigns/v1/{campaignId}/rules", rule);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CampaignDto>(response);
    }

    // A rule reacting to registrations, saved whole.
    public static object Rule(string name, int priority, object[] conditions, params object[] rewardEvents)
        => new { name, triggerType = "ConsumerRegistered", priority, conditions, rewardEvents };

    public static object Condition(string field, string @operator, params string[] values) => new { field, @operator, values };

    public static object Reward(string name, decimal points, bool oncePerConsumer = true)
        => new { name, rewardType = "GrantCredits", points, oncePerConsumer };

    public async Task<CampaignDto> ChangeStatusAsync(string token, Guid campaignId, string action)
    {
        using var response = await SendAsync(token, HttpMethod.Post, $"/api/campaigns/v1/{campaignId}/{action}", new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CampaignDto>(response);
    }

    public async Task<CampaignRunDto> ProcessAsync()
    {
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Post, "/api/campaigns/v1/process", new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CampaignRunDto>(response);
    }

    // For a finally: ends it if it's still running, whatever state the fact left it in.
    public async Task EndQuietlyAsync(Guid campaignId)
    {
        using var _ = await SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaignId}/end", new { });
    }

    public async Task<CampaignDto> GetCampaignAsync(Guid campaignId)
    {
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1/{campaignId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CampaignDto>(response);
    }

    public async Task<List<RewardRedemptionDto>> GetRedemptionsAsync(Guid campaignId)
    {
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1/{campaignId}/redemptions?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadDataAsync<PaginatedDto<RewardRedemptionDto>>(response)).Items;
    }

    // What one point of the Credit product's default variant costs in AUD right now.
    public async Task<decimal> CreditPriceAsync()
    {
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/products/v1?pageSize=500");
        var credit = Assert.Single((await PaginatedData<CatalogueProductDto>.ReadAsync(response)).Items, p => p.Code == "CREDIT");
        return Assert.Single(credit.Variants, v => v.IsDefault).PriceIn("AUD")!.Value;
    }

    public Task<HttpResponseMessage> SendAsync(string token, HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        }
        return _fx.BackOfficeApi.SendAsync(request);
    }

    public static async Task<T> ReadDataAsync<T>(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonDefaults.Options);
        if (body is null || body.Data is null)
        {
            throw new InvalidOperationException($"Response had no data. Status={response.StatusCode}");
        }
        return body.Data;
    }
}

internal sealed class CampaignDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid FunderId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? MaxRedemptions { get; set; }
    public int IssuedRedemptions { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<CampaignRuleDto> Rules { get; set; } = [];
    public CampaignTotalsDto Totals { get; set; } = new();
}

internal sealed class CampaignRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TriggerType { get; set; } = string.Empty;
    public int Priority { get; set; }
    public List<CampaignConditionDto> Conditions { get; set; } = [];
    public List<CampaignRewardEventDto> RewardEvents { get; set; } = [];
}

internal sealed class CampaignConditionDto
{
    public string Field { get; set; } = string.Empty;
    public string Operator { get; set; } = string.Empty;
    public List<string> Values { get; set; } = [];
}

internal sealed class CampaignRewardEventDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public bool OncePerConsumer { get; set; }
}

internal sealed class CampaignTotalsDto
{
    public int Pending { get; set; }
    public int Granted { get; set; }
    public int Declined { get; set; }
    public int Cancelled { get; set; }
    public decimal PendingPoints { get; set; }
    public decimal GrantedPoints { get; set; }
    public decimal AmountSpent { get; set; }
    public decimal? CreditPrice { get; set; }
    public decimal FunderAvailable { get; set; }
    public bool LowBudget { get; set; }
}

internal sealed class RewardRedemptionDto
{
    public Guid Id { get; set; }
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string RewardEventName { get; set; } = string.Empty;
    public Guid ConsumerId { get; set; }
    public decimal Points { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? DeclineReason { get; set; }
    public Guid? TransactionId { get; set; }
}

internal sealed class CampaignRunDto
{
    public int DiscoveredEvents { get; set; }
    public int EvaluatedEvents { get; set; }
    public int IssuedRedemptions { get; set; }
    public int DeclinedRedemptions { get; set; }
    public int GrantedRedemptions { get; set; }
    public int PendingRedemptions { get; set; }
}

internal sealed class CampaignCatalogueDto
{
    public List<CampaignTriggerDto> Triggers { get; set; } = [];
    public List<CampaignFieldDto> Fields { get; set; } = [];
}

internal sealed class CampaignTriggerDto
{
    public string Trigger { get; set; } = string.Empty;
    public List<string> Fields { get; set; } = [];
}

internal sealed class CampaignFieldDto
{
    public string Field { get; set; } = string.Empty;
    public string ValueKind { get; set; } = string.Empty;
    public List<string> Options { get; set; } = [];
}

internal sealed class PaginatedDto<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int TotalFilteredCount { get; set; }
}
