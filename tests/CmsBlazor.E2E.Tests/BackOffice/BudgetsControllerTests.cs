using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// Budgets: every back-office account -- whatever its role -- owns one, holding MONEY in the real
// currencies its owner adds to it (any active one, never credits), a balance per currency; an empty
// currency can be removed again, keeping its history. Only the owner deposits into it, with one of
// their own payment methods; a deposit counts once an admin completes it. Every movement in or out is
// a ledger row naming its transaction.
[Collection("E2E")]
public sealed class BudgetsControllerTests
{
    private readonly E2EFixture _fx;

    public BudgetsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    // An Editor -- not an admin -- manages its own budget end to end, except confirming a deposit.
    [Fact]
    public async Task Any_account_deposits_into_its_own_budget_and_the_money_counts_once_an_admin_completes_it()
    {
        var (editorId, editorToken) = await _fx.CreateAndLoginBackOfficeUserAsync("Editor", "E2E Budget Editor");

        // Every account owns a budget from the start -- holding no currency until its owner adds one.
        using var emptyResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine");
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        var empty = await ReadDataAsync<BudgetDto>(emptyResponse);
        Assert.Equal(editorId, empty.OwnerId);
        Assert.Empty(empty.Balances);

        // What it can hold: every active real currency, never credits -- listed for any role.
        using var currenciesResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/currencies?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, currenciesResponse.StatusCode);
        var currencies = (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items;
        Assert.Contains(currencies, c => c.Code == "AUD");
        Assert.Contains(currencies, c => c.Code == "USD");
        Assert.All(currencies, c => Assert.True(c.IsActive && !c.IsInternal));

        using var addResponse = await SendAsync(editorToken, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "usd" });
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var withUsd = Assert.Single((await ReadDataAsync<BudgetDto>(addResponse)).Balances);
        Assert.Equal("USD", withUsd.CurrencyCode);
        Assert.Equal(0m, withUsd.Balance);
        Assert.True(withUsd.CanRemove);
        using var addAgainResponse = await SendAsync(editorToken, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "USD" });
        Assert.Equal(HttpStatusCode.BadRequest, addAgainResponse.StatusCode);

        // Its own payment methods -- never a "Budget" one.
        using var methodResponse = await SendAsync(editorToken, HttpMethod.Post, "/api/budgets/v1/mine/payment-methods", new
        {
            paymentType = "BankTransfer", displayName = "E2E Editor Account"
        });
        Assert.Equal(HttpStatusCode.OK, methodResponse.StatusCode);
        var method = await ReadDataAsync<PaymentMethodDto>(methodResponse);
        Assert.Equal(editorId, method.OwnerId);
        Assert.Equal("BackOfficeUser", method.OwnerType);
        using var budgetMethodResponse = await SendAsync(editorToken, HttpMethod.Post, "/api/budgets/v1/mine/payment-methods", new
        {
            paymentType = "Budget", displayName = "E2E Budget"
        });
        Assert.Equal(HttpStatusCode.BadRequest, budgetMethodResponse.StatusCode);
        using var methodsResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine/payment-methods?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, methodsResponse.StatusCode);
        Assert.Contains((await PaginatedData<PaymentMethodDto>.ReadAsync(methodsResponse)).Items, m => m.Id == method.Id);

        // Only into a currency the budget holds.
        using var notHeldResponse = await Deposit(editorToken, "AUD", 40m, method.Id);
        Assert.Equal(HttpStatusCode.BadRequest, notHeldResponse.StatusCode);

        // Money in from outside the system: no From party, nothing moves yet.
        using var depositResponse = await SendAsync(editorToken, HttpMethod.Post, "/api/budgets/v1/mine/deposits", new
        {
            currencyCode = "usd", amount = 250.50m, paymentMethodId = method.Id
        });
        Assert.Equal(HttpStatusCode.OK, depositResponse.StatusCode);
        var deposit = await ReadDataAsync<TransactionDto>(depositResponse);
        Assert.Equal("Pending", deposit.Status);
        Assert.Equal("Deposit", deposit.TransactionType);
        Assert.Equal(250.50m, deposit.Amount);
        Assert.Equal("USD", deposit.CurrencyCode);
        Assert.Null(deposit.FromPartyId);
        Assert.Null(deposit.FromPartyType);
        Assert.Equal(editorId, deposit.ToPartyId);
        Assert.Equal("BackOfficeUser", deposit.ToPartyType);
        Assert.Equal("BankTransfer", deposit.PaymentType);
        Assert.Equal(method.Id, deposit.PaymentMethodId);
        Assert.Equal(editorId, deposit.PayerId);

        // Still empty, but a deposit into it is open -- so it can't be removed yet.
        using var pendingBudgetResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var pendingUsd = Balance(await ReadDataAsync<BudgetDto>(pendingBudgetResponse), "USD");
        Assert.Equal(0m, pendingUsd.Balance);
        Assert.False(pendingUsd.CanRemove);
        using var removePendingResponse = await SendAsync(editorToken, HttpMethod.Delete, "/api/budgets/v1/mine/currencies/USD");
        Assert.Equal(HttpStatusCode.BadRequest, removePendingResponse.StatusCode);
        using var depositsResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine/deposits?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, depositsResponse.StatusCode);
        Assert.Equal("Pending", Assert.Single((await PaginatedData<TransactionDto>.ReadAsync(depositsResponse)).Items, d => d.Id == deposit.Id).Status);

        // Confirming the money arrived is an admin's call.
        using var selfCompleteResponse = await SendAsync(editorToken, HttpMethod.Put, $"/api/transactions/v1/{deposit.Id}/status", new { status = "Completed" });
        Assert.Equal(HttpStatusCode.Forbidden, selfCompleteResponse.StatusCode);
        using var completeResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Put, $"/api/transactions/v1/{deposit.Id}/status", new { status = "Completed" });
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        // In its own currency's balance, with an Incoming ledger row naming the deposit.
        using var budgetResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var budget = await ReadDataAsync<BudgetDto>(budgetResponse);
        Assert.Equal(250.50m, Balance(budget, "USD").Balance);
        Assert.False(Balance(budget, "USD").CanRemove);
        using var removeFundedResponse = await SendAsync(editorToken, HttpMethod.Delete, "/api/budgets/v1/mine/currencies/USD");
        Assert.Equal(HttpStatusCode.BadRequest, removeFundedResponse.StatusCode);
        using var historyResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine/history?currencyCode=USD&pageSize=500");
        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        var incoming = Assert.Single((await PaginatedData<BudgetHistoryDto>.ReadAsync(historyResponse)).Items);
        Assert.Equal("Incoming", incoming.TransactionType);
        Assert.Equal(deposit.Id, incoming.TransactionId);
        Assert.Equal("USD", incoming.CurrencyCode);
        Assert.Equal(250.50m, incoming.Amount);
        Assert.Equal(250.50m, incoming.BalanceAfter);

        // A cancelled deposit moves nothing and writes no ledger row -- and leaves the currency empty,
        // so it can be removed again.
        await AddCurrencyAsync(editorToken, "AUD");
        using var secondResponse = await Deposit(editorToken, "AUD", 40m, method.Id);
        var second = await ReadDataAsync<TransactionDto>(secondResponse);
        using var cancelResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Put, $"/api/transactions/v1/{second.Id}/status", new { status = "Cancelled" });
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        using var afterCancelResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var afterCancelAud = Balance(await ReadDataAsync<BudgetDto>(afterCancelResponse), "AUD");
        Assert.Equal(0m, afterCancelAud.Balance);
        Assert.True(afterCancelAud.CanRemove);
        using var allHistoryResponse = await SendAsync(editorToken, HttpMethod.Get, "/api/budgets/v1/mine/history?pageSize=500");
        Assert.Single((await PaginatedData<BudgetHistoryDto>.ReadAsync(allHistoryResponse)).Items);

        using var removeResponse = await SendAsync(editorToken, HttpMethod.Delete, "/api/budgets/v1/mine/currencies/aud");
        Assert.Equal(HttpStatusCode.OK, removeResponse.StatusCode);
        Assert.Equal(["USD"], (await ReadDataAsync<BudgetDto>(removeResponse)).Balances.Select(b => b.CurrencyCode));
        using var removeAgainResponse = await SendAsync(editorToken, HttpMethod.Delete, "/api/budgets/v1/mine/currencies/AUD");
        Assert.Equal(HttpStatusCode.NotFound, removeAgainResponse.StatusCode);

        using var deleteResponse = await SendAsync(editorToken, HttpMethod.Delete, $"/api/budgets/v1/mine/payment-methods/{method.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task Deposits_are_refused_in_credits_or_with_anybody_elses_or_a_non_money_payment_method()
    {
        var (_, token) = await _fx.CreateAndLoginBackOfficeUserAsync("Author");
        await AddCurrencyAsync(token, "AUD");
        var method = await CreateMyMethodAsync(token, "CreditCard");
        var creditPoints = await CreateMyMethodAsync(token, "CreditPoint");
        var (_, otherToken) = await _fx.CreateAndLoginBackOfficeUserAsync("Author");
        var othersMethod = await CreateMyMethodAsync(otherToken, "BankTransfer");

        // A budget never holds credits, and only active real currencies -- nor can it add them.
        using var addCreditResponse = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "CREDIT" });
        Assert.Equal(HttpStatusCode.BadRequest, addCreditResponse.StatusCode);
        using var addUnknownResponse = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "XYZ" });
        Assert.Equal(HttpStatusCode.NotFound, addUnknownResponse.StatusCode);
        var inactive = await CreateCurrencyAsync();
        using var deactivateResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Put, $"/api/currencies/v1/{inactive.Id}", new
        {
            name = inactive.Name, symbol = inactive.Symbol, decimalPlaces = inactive.DecimalPlaces, isActive = false
        });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        using var addInactiveResponse = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = inactive.Code });
        Assert.Equal(HttpStatusCode.BadRequest, addInactiveResponse.StatusCode);
        using var currenciesResponse = await SendAsync(token, HttpMethod.Get, "/api/budgets/v1/currencies?pageSize=500");
        var currencies = (await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items;
        Assert.DoesNotContain(currencies, c => c.Code == "CREDIT" || c.Code == inactive.Code);
        using var removeNotHeldResponse = await SendAsync(token, HttpMethod.Delete, "/api/budgets/v1/mine/currencies/USD");
        Assert.Equal(HttpStatusCode.NotFound, removeNotHeldResponse.StatusCode);

        using var creditResponse = await Deposit(token, "CREDIT", 10m, method.Id);
        Assert.Equal(HttpStatusCode.BadRequest, creditResponse.StatusCode);
        using var unknownCurrencyResponse = await Deposit(token, "XYZ", 10m, method.Id);
        Assert.Equal(HttpStatusCode.BadRequest, unknownCurrencyResponse.StatusCode);
        using var zeroResponse = await Deposit(token, "AUD", 0m, method.Id);
        Assert.Equal(HttpStatusCode.BadRequest, zeroResponse.StatusCode);
        using var tooFineResponse = await Deposit(token, "AUD", 1.005m, method.Id);
        Assert.Equal(HttpStatusCode.BadRequest, tooFineResponse.StatusCode);

        // Only with one's OWN method -- NotFound for anybody else's -- and only with money.
        using var othersResponse = await Deposit(token, "AUD", 10m, othersMethod.Id);
        Assert.Equal(HttpStatusCode.NotFound, othersResponse.StatusCode);
        using var creditPointResponse = await Deposit(token, "AUD", 10m, creditPoints.Id);
        Assert.Equal(HttpStatusCode.BadRequest, creditPointResponse.StatusCode);

        // Nor can anybody delete somebody else's method.
        using var deleteOthersResponse = await SendAsync(token, HttpMethod.Delete, $"/api/budgets/v1/mine/payment-methods/{othersMethod.Id}");
        Assert.Equal(HttpStatusCode.NotFound, deleteOthersResponse.StatusCode);

        // And no deposit means nothing to show.
        using var depositsResponse = await SendAsync(token, HttpMethod.Get, "/api/budgets/v1/mine/deposits?pageSize=500");
        Assert.Empty((await PaginatedData<TransactionDto>.ReadAsync(depositsResponse)).Items);
    }

    [Fact]
    public async Task Another_accounts_budget_is_readable_by_an_admin_only()
    {
        var (editorId, editorToken) = await _fx.CreateAndLoginBackOfficeUserAsync("Editor");
        using var mineResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var adminId = (await ReadDataAsync<BudgetDto>(mineResponse)).OwnerId;

        using var byIdResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/budgets/v1/{editorId}");
        Assert.Equal(HttpStatusCode.OK, byIdResponse.StatusCode);
        Assert.Equal(editorId, (await ReadDataAsync<BudgetDto>(byIdResponse)).OwnerId);
        using var historyByIdResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/budgets/v1/{editorId}/history?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, historyByIdResponse.StatusCode);
        Assert.Empty((await PaginatedData<BudgetHistoryDto>.ReadAsync(historyByIdResponse)).Items);

        using var forbiddenResponse = await SendAsync(editorToken, HttpMethod.Get, $"/api/budgets/v1/{adminId}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);
        using var forbiddenHistoryResponse = await SendAsync(editorToken, HttpMethod.Get, $"/api/budgets/v1/{adminId}/history?pageSize=500");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenHistoryResponse.StatusCode);

        using var unknownResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/budgets/v1/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);

        using var anonymousResponse = await _fx.BackOfficeApi.GetAsync("/api/budgets/v1/mine");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
    }

    // Any active real currency can be added -- one an admin creates later included -- and a currency
    // whose money has all been spent can be removed with its history kept, then added back as it was.
    [Fact]
    public async Task A_budget_holds_any_added_currency_and_an_emptied_one_is_removed_with_its_history_kept()
    {
        var (sellerId, sellerToken) = await _fx.CreateAndLoginBackOfficeUserAsync("Admin", "E2E Currency Admin");
        var method = await CreateMyMethodAsync(sellerToken, "BankTransfer");

        // A currency that didn't exist when the budget was opened.
        var created = await CreateCurrencyAsync();
        using var currenciesResponse = await SendAsync(sellerToken, HttpMethod.Get, "/api/budgets/v1/currencies?pageSize=500");
        Assert.Contains((await PaginatedData<CatalogueCurrencyDto>.ReadAsync(currenciesResponse)).Items, c => c.Code == created.Code);
        await AddCurrencyAsync(sellerToken, created.Code);
        var newDeposit = await DepositAndCompleteAsync(sellerToken, created.Code, 75m, method.Id);
        Assert.Equal(created.Code, newDeposit.CurrencyCode);

        // AUD, the Credit product's currency: paid in, then spent in full on a sale.
        var price = await CreditPriceAsync();
        await AddCurrencyAsync(sellerToken, "AUD");
        await DepositAndCompleteAsync(sellerToken, "AUD", price * 10m, method.Id);
        var consumer = await CreateConsumerAsync();
        using var saleResponse = await SendAsync(sellerToken, HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "Consumer", toPartyId = consumer, currencyCode = "AUD", points = 10m
        });
        Assert.Equal(HttpStatusCode.OK, saleResponse.StatusCode);
        var sale = await ReadDataAsync<TransactionDto>(saleResponse);
        using var completeSaleResponse = await SendAsync(sellerToken, HttpMethod.Put, $"/api/transactions/v1/{sale.Id}/status", new { status = "Completed" });
        Assert.Equal(HttpStatusCode.OK, completeSaleResponse.StatusCode);

        using var spentResponse = await SendAsync(sellerToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var spent = await ReadDataAsync<BudgetDto>(spentResponse);
        Assert.Equal(75m, Balance(spent, created.Code).Balance);
        Assert.False(Balance(spent, created.Code).CanRemove);
        Assert.Equal(0m, Balance(spent, "AUD").Balance);
        Assert.True(Balance(spent, "AUD").CanRemove);

        // Removed: gone from the budget, but its ledger still reads in full.
        using var removeResponse = await SendAsync(sellerToken, HttpMethod.Delete, "/api/budgets/v1/mine/currencies/AUD");
        Assert.Equal(HttpStatusCode.OK, removeResponse.StatusCode);
        Assert.DoesNotContain((await ReadDataAsync<BudgetDto>(removeResponse)).Balances, b => b.CurrencyCode == "AUD");
        using var historyResponse = await SendAsync(sellerToken, HttpMethod.Get, "/api/budgets/v1/mine/history?currencyCode=AUD&pageSize=500");
        var audHistory = (await PaginatedData<BudgetHistoryDto>.ReadAsync(historyResponse)).Items;
        Assert.Equal(2, audHistory.Count);
        Assert.Contains(audHistory, h => h.TransactionType == "Outgoing" && h.TransactionId == sale.Id && h.BalanceAfter == 0m);

        // A removed currency pays for nothing and takes no deposits.
        using var refusedSaleResponse = await SendAsync(sellerToken, HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "Consumer", toPartyId = consumer, currencyCode = "AUD", points = 1m
        });
        Assert.Equal(HttpStatusCode.BadRequest, refusedSaleResponse.StatusCode);
        using var refusedDepositResponse = await Deposit(sellerToken, "AUD", 5m, method.Id);
        Assert.Equal(HttpStatusCode.BadRequest, refusedDepositResponse.StatusCode);

        // Added back: the same balance, where its ledger left off.
        var restored = await AddCurrencyAsync(sellerToken, "AUD");
        Assert.Equal(0m, Balance(restored, "AUD").Balance);
        using var restoredHistoryResponse = await SendAsync(sellerToken, HttpMethod.Get, "/api/budgets/v1/mine/history?currencyCode=AUD&pageSize=500");
        Assert.Equal(2, ((await PaginatedData<BudgetHistoryDto>.ReadAsync(restoredHistoryResponse)).Items).Count);

        // An admin reading this budget sees the same currencies.
        using var byIdResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/budgets/v1/{sellerId}");
        Assert.Equal(
            restored.Balances.Select(b => b.CurrencyCode),
            (await ReadDataAsync<BudgetDto>(byIdResponse)).Balances.Select(b => b.CurrencyCode));
    }

    // The ledger must explain every balance on its own -- the seeded opening balance included, now
    // the owner's own deposit -- and Reserved must be exactly what the owner's open sales promise, in
    // that currency. Checked against whatever state the other facts left behind.
    [Fact]
    public async Task The_seeded_admins_budget_reconciles_with_its_ledger_and_open_sales()
    {
        var consumer = await CreateConsumerAsync();
        using var openSaleResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "Consumer", toPartyId = consumer, currencyCode = "AUD", points = 12m
        });
        Assert.Equal(HttpStatusCode.OK, openSaleResponse.StatusCode);

        using var budgetResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var budget = await ReadDataAsync<BudgetDto>(budgetResponse);
        using var historyResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/budgets/v1/mine/history?pageSize=500");
        var history = (await PaginatedData<BudgetHistoryDto>.ReadAsync(historyResponse)).Items;
        using var transactionsResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/transactions/v1?partyId={budget.OwnerId}&pageSize=500");
        var transactions = (await PaginatedData<TransactionDto>.ReadAsync(transactionsResponse)).Items;

        // The opening balance is a Completed deposit from outside the system, like any other.
        Assert.All(history, h => Assert.NotEqual(Guid.Empty, h.TransactionId));
        Assert.Contains(transactions, t => t.FromPartyId == null && t.TransactionType == "Deposit" && t.Status == "Completed" && t.Amount == 1_000_000m);

        foreach (var balance in budget.Balances)
        {
            var ledger = history
                .Where(h => h.CurrencyCode == balance.CurrencyCode)
                .Sum(h => h.TransactionType == "Incoming" ? h.Amount : -h.Amount);
            Assert.Equal(balance.Balance, ledger);

            var promised = transactions
                .Where(t => t.FromPartyId == budget.OwnerId && t.CurrencyCode == balance.CurrencyCode && t.Status is "Pending" or "Processing")
                .Sum(t => t.Amount);
            Assert.Equal(balance.Reserved, promised);
        }

        Assert.True(Balance(budget, "AUD").Reserved >= 12m);
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private static BudgetBalanceDto Balance(BudgetDto budget, string currencyCode)
        => Assert.Single(budget.Balances, b => b.CurrencyCode == currencyCode);

    private Task<HttpResponseMessage> Deposit(string token, string currencyCode, decimal amount, Guid paymentMethodId)
        => SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/deposits", new { currencyCode, amount, paymentMethodId });

    private async Task<BudgetDto> AddCurrencyAsync(string token, string currencyCode)
    {
        using var response = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<BudgetDto>(response);
    }

    // Created by the owner, completed by the seeded admin -- the money arrived.
    private async Task<TransactionDto> DepositAndCompleteAsync(string token, string currencyCode, decimal amount, Guid paymentMethodId)
    {
        using var depositResponse = await Deposit(token, currencyCode, amount, paymentMethodId);
        Assert.Equal(HttpStatusCode.OK, depositResponse.StatusCode);
        var deposit = await ReadDataAsync<TransactionDto>(depositResponse);
        using var completeResponse = await SendAsync(_fx.AdminAccessToken, HttpMethod.Put, $"/api/transactions/v1/{deposit.Id}/status", new { status = "Completed" });
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
        return deposit;
    }

    // A fresh real currency, created by the seeded admin -- a unique code, since currencies are never deleted.
    private async Task<CatalogueCurrencyDto> CreateCurrencyAsync()
    {
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Post, "/api/currencies/v1", new
        {
            code = $"b{Guid.NewGuid():N}"[..8], name = "E2E Budget Dollar", symbol = "B$", decimalPlaces = 2
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<CatalogueCurrencyDto>(response);
    }

    // What one point of the Credit product's default variant costs now, in AUD.
    private async Task<decimal> CreditPriceAsync()
    {
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/products/v1?pageSize=500");
        var credit = Assert.Single((await PaginatedData<CatalogueProductDto>.ReadAsync(response)).Items, p => p.Code == "CREDIT");
        return Assert.Single(credit.Variants, v => v.IsDefault).PriceIn("AUD")!.Value;
    }

    private async Task<PaymentMethodDto> CreateMyMethodAsync(string token, string paymentType)
    {
        using var response = await SendAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/payment-methods", new { paymentType, displayName = $"E2E {paymentType}" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<PaymentMethodDto>(response);
    }

    private async Task<Guid> CreateConsumerAsync()
    {
        var email = $"e2e-budget-{Guid.NewGuid():N}@example.com";
        using var response = await SendAsync(_fx.AdminAccessToken, HttpMethod.Post, "/api/consumers/v1", new
        {
            email, userName = email, fullName = "E2E Budget Consumer", password = "E2ePassw0rd!"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadDataAsync<ConsumerDto>(response)).Id;
    }

    private Task<HttpResponseMessage> SendAsync(string token, HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, token);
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

internal sealed class BudgetDto
{
    public Guid OwnerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public List<BudgetBalanceDto> Balances { get; set; } = [];
}

internal sealed class BudgetBalanceDto
{
    public string CurrencyCode { get; set; } = string.Empty;
    public bool CurrencyIsActive { get; set; }
    public decimal Balance { get; set; }
    public decimal Reserved { get; set; }
    public decimal Available { get; set; }
    public bool CanRemove { get; set; }
}

internal sealed class BudgetHistoryDto
{
    public Guid TransactionId { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
}
