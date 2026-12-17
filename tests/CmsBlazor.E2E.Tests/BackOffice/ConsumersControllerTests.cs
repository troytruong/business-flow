using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

[Collection("E2E")]
public sealed class ConsumersControllerTests
{
    private readonly E2EFixture _fx;

    public ConsumersControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    [Fact]
    public async Task Create_consumer_appears_in_list_and_can_be_updated_and_deleted()
    {
        var email = $"e2e-consumer-{Guid.NewGuid():N}@example.com";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Test Consumer",
            password = "E2ePassw0rd!"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        using var getResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var listResponse = await SendAsync(HttpMethod.Get, "/api/consumers/v1?pageSize=100");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadPaginatedDataAsync<ConsumerDto>(listResponse);
        Assert.Contains(list.Items, c => c.Id == created.Id);

        const string updatedFullName = "E2E Updated Consumer";
        using var updateResponse = await SendAsync(HttpMethod.Put, $"/api/consumers/v1/{created.Id}", new
        {
            fullName = updatedFullName,
            email
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadDataAsync<ConsumerDto>(updateResponse);
        Assert.Equal(updatedFullName, updated.FullName);

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        Assert.True(deleteResponse.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Admin_reset_password_forces_a_password_change_on_the_consumers_next_login()
    {
        var email = $"e2e-resetpw-{Guid.NewGuid():N}@example.com";
        const string newPassword = "AdminSetPassw0rd!1";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Reset Password Consumer",
            password = "OriginalPassw0rd!1"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        try
        {
            using var resetResponse = await SendAsync(HttpMethod.Post, $"/api/consumers/v1/{created.Id}/reset-password", new { newPassword });
            Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

            // The admin never needs to know the consumer's original password -- logging in with
            // the NEW one is what proves the reset actually took effect, and MustChangePassword
            // must be surfaced so the WebUI can force the change-password page immediately.
            using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/login")
            {
                Content = JsonContent.Create(new { email, password = newPassword }, options: JsonDefaults.Options)
            };
            loginRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _fx.PartnerAccessToken);
            loginRequest.Headers.Add("X-Scope", "publicsite.auth.login");
            using var loginResponse = await _fx.IdentityApi.SendAsync(loginRequest);

            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
            var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
            Assert.NotNull(tokens);
            Assert.True(tokens!.MustChangePassword);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        }
    }

    [Fact]
    public async Task Admin_reset_password_with_a_weak_password_is_rejected()
    {
        var email = $"e2e-resetpw-weak-{Guid.NewGuid():N}@example.com";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Weak Reset Consumer",
            password = "OriginalPassw0rd!1"
        });
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        try
        {
            using var resetResponse = await SendAsync(HttpMethod.Post, $"/api/consumers/v1/{created.Id}/reset-password", new { newPassword = "weak" });
            Assert.Equal(HttpStatusCode.BadRequest, resetResponse.StatusCode);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        }
    }

    [Fact]
    public async Task SetConsumerRole_cycles_through_every_assignable_role()
    {
        var email = $"e2e-setrole-{Guid.NewGuid():N}@example.com";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Set Role Consumer",
            password = "OriginalPassw0rd!1"
        });
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        try
        {
            Assert.Equal("NDISParticipant", created.Role);

            using var providerResponse = await SendAsync(HttpMethod.Put, $"/api/consumers/v1/{created.Id}/role", new { role = "NDISProvider" });
            Assert.Equal(HttpStatusCode.OK, providerResponse.StatusCode);
            var promotedToProvider = await ReadDataAsync<ConsumerDto>(providerResponse);
            Assert.Equal("NDISProvider", promotedToProvider.Role);

            using var coordinatorResponse = await SendAsync(HttpMethod.Put, $"/api/consumers/v1/{created.Id}/role", new { role = "NDISSupportCoordinator" });
            Assert.Equal(HttpStatusCode.OK, coordinatorResponse.StatusCode);
            var promotedToCoordinator = await ReadDataAsync<ConsumerDto>(coordinatorResponse);
            Assert.Equal("NDISSupportCoordinator", promotedToCoordinator.Role);

            // A consumer holds exactly one of the three assignable roles at a time -- setting it
            // back proves the handler drops the old role rather than just accumulating roles.
            using var backToParticipantResponse = await SendAsync(HttpMethod.Put, $"/api/consumers/v1/{created.Id}/role", new { role = "NDISParticipant" });
            Assert.Equal(HttpStatusCode.OK, backToParticipantResponse.StatusCode);
            var demoted = await ReadDataAsync<ConsumerDto>(backToParticipantResponse);
            Assert.Equal("NDISParticipant", demoted.Role);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        }
    }

    [Fact]
    public async Task SetConsumerRole_with_an_unassignable_role_is_rejected()
    {
        var email = $"e2e-setrole-invalid-{Guid.NewGuid():N}@example.com";

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Invalid Role Consumer",
            password = "OriginalPassw0rd!1"
        });
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        try
        {
            using var response = await SendAsync(HttpMethod.Put, $"/api/consumers/v1/{created.Id}/role", new { role = "NotARealRole" });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        }
    }

    [Fact]
    public async Task GetConsumerById_reports_current_consents_and_consent_history_matches_registration()
    {
        // Consents are only ever recorded by self-registration (PublicSiteAuthController.Register)
        // -- a BackOffice-created consumer (the other tests' /api/consumers/v1 POST) starts with
        // none, so this test registers through Identity.WebApi instead to exercise both new
        // Consumers endpoints against real data.
        var email = $"e2e-consents-{Guid.NewGuid():N}@example.com";

        var consumerId = await _fx.RegisterConsumerViaEmailVerificationAsync(email, fullName: "E2E Consent Consumer");

        try
        {
            using var getResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{consumerId}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var consumer = await ReadDataAsync<ConsumerDto>(getResponse);

            Assert.Equal(2, consumer.Consents.Count);
            Assert.All(consumer.Consents, c => Assert.Equal("OptIn", c.Status));
            Assert.All(consumer.Consents, c => Assert.NotEqual(default, c.InteractionDate));
            Assert.Contains(consumer.Consents, c => c.ConsentType == "AdminContact");
            Assert.Contains(consumer.Consents, c => c.ConsentType == "PrivacyPolicy");

            using var historyResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{consumerId}/consents/history?pageSize=500");
            Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
            var history = (await PaginatedData<ConsumerConsentHistoryDto>.ReadAsync(historyResponse)).Items;

            Assert.Equal(2, history.Count);
            Assert.All(history, h => Assert.Equal("OptIn", h.Status));
            Assert.All(history, h => Assert.NotEqual(default, h.InteractionDate));
            Assert.Contains(history, h => h.ConsentType == "AdminContact");
            Assert.Contains(history, h => h.ConsentType == "PrivacyPolicy");

            // The two consent types are separate tables, paged together: one type narrows the page.
            using var privacyResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{consumerId}/consents/history?consentType=PrivacyPolicy");
            var privacy = await PaginatedData<ConsumerConsentHistoryDto>.ReadAsync(privacyResponse);
            Assert.Equal("PrivacyPolicy", Assert.Single(privacy.Items).ConsentType);
            Assert.Equal(2, privacy.TotalCount);
            Assert.Equal(1, privacy.TotalFilteredCount);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{consumerId}");
        }
    }

    [Fact]
    public async Task GetConsumerConsentHistory_for_an_unknown_id_returns_not_found()
    {
        using var response = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{Guid.NewGuid()}/consents/history?pageSize=500");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetConsumerCredit_for_a_brand_new_consumer_returns_a_zero_balance()
    {
        var email = $"e2e-credit-zero-{Guid.NewGuid():N}@example.com";
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Zero Credit Consumer",
            password = "E2ePassw0rd!1"
        });
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        try
        {
            // No transaction has ever credited this consumer -- 200 with Balance 0, not a 404.
            using var getResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{created.Id}/credits");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            var credit = await ReadDataAsync<ConsumerCreditDto>(getResponse);
            Assert.Equal(0m, credit.Balance);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        }
    }

    // A consumer's credits only ever move through a transaction: there is no manual adjustment, and
    // every ledger row names the transaction that moved it.
    [Fact]
    public async Task Consumer_credits_only_move_through_transactions()
    {
        var email = $"e2e-credit-{Guid.NewGuid():N}@example.com";
        using var createResponse = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = "E2E Credit Consumer",
            password = "E2ePassw0rd!1"
        });
        var created = await ReadDataAsync<ConsumerDto>(createResponse);

        try
        {
            using var adjustResponse = await SendAsync(HttpMethod.Post, $"/api/consumers/v1/{created.Id}/credits/adjust", new
            {
                transactionType = "Incoming",
                amount = 100m,
                reason = "E2E top-up"
            });
            Assert.Equal(HttpStatusCode.NotFound, adjustResponse.StatusCode);

            // An admin credit sale, completed -- the only way credits reach a consumer from the BackOffice.
            await _fx.FundConsumerAsync(created.Id, 100m);

            using var getResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{created.Id}/credits");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            Assert.Equal(100m, (await ReadDataAsync<ConsumerCreditDto>(getResponse)).Balance);

            using var historyResponse = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{created.Id}/credits/history?pageSize=500");
            Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
            var incoming = Assert.Single((await PaginatedData<ConsumerCreditHistoryDto>.ReadAsync(historyResponse)).Items);
            Assert.Equal("Incoming", incoming.TransactionType);
            Assert.Equal(100m, incoming.Amount);
            Assert.Equal(100m, incoming.BalanceAfter);
            Assert.NotEqual(Guid.Empty, incoming.TransactionId);

            using var transactionResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1/{incoming.TransactionId}");
            Assert.Equal(HttpStatusCode.OK, transactionResponse.StatusCode);
        }
        finally
        {
            await SendAsync(HttpMethod.Delete, $"/api/consumers/v1/{created.Id}");
        }
    }

    [Fact]
    public async Task GetConsumerCreditHistory_for_an_unknown_id_returns_not_found()
    {
        using var response = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{Guid.NewGuid()}/credits/history?pageSize=500");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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

internal sealed class ConsumerDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<ConsumerConsentDto> Consents { get; set; } = [];
}

internal sealed class ConsumerConsentDto
{
    public string ConsentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime InteractionDate { get; set; }
    public DateTime LastUpdatedDate { get; set; }
}

internal sealed class ConsumerConsentHistoryDto
{
    public string ConsentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime InteractionDate { get; set; }
    public DateTime ChangedDate { get; set; }
}

internal sealed class ConsumerCreditDto
{
    public Guid Id { get; set; }
    public Guid ConsumerId { get; set; }
    public decimal Balance { get; set; }
    public decimal Reserved { get; set; }
    public decimal Available { get; set; }
}

internal sealed class ConsumerCreditHistoryDto
{
    public Guid TransactionId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime ChangedDate { get; set; }
}
