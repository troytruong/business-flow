using System.Net;
using System.Net.Http.Json;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.Infrastructure.HttpRequestExtensions;

namespace CmsBlazor.E2E.Tests.BackOffice;

// Drives an admin's CREDIT SALE over real HTTP and checks BOTH sides every time, each in its own
// units: the calling admin's BUDGET pays the sale's PRICE in money (points x the variant's price, in
// the Credit product's currency -- AUD), and the consumer's CREDITS receive the POINTS. The price is
// held on the budget when the sale is created, paid out when it completes (an Outgoing ledger row),
// and given back when it is cancelled; the consumer is paid in (an Incoming row) only on completion.
//
// Budgets themselves -- the owner's deposits, reads, reconciliation -- are covered in
// BudgetsControllerTests. There is no admin-to-admin top-up: only a budget's owner deposits into it.
[Collection("E2E")]
public sealed class TransactionsControllerTests
{
    private readonly E2EFixture _fx;

    public TransactionsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
    }

    // Reprices the SEEDED Credit variant so money and points differ (1.50 AUD per point), and always
    // puts the price back -- every consumer the fixture funds is sold credits through it.
    [Fact]
    public async Task Credit_sale_holds_its_price_on_the_admins_budget_and_completing_it_pays_the_price_and_delivers_the_points()
    {
        // A consumer with no payment method at all -- an admin can still sell to them.
        var recipient = await CreateConsumerAsync("recipient");
        var credit = await GetCreditProductAsync();
        var variant = Assert.Single(credit.Variants, v => v.IsDefault);
        Assert.Equal("POINT", credit.UnitTypeCode);
        var originalPrice = variant.PriceIn("AUD")!.Value;
        var audId = await GetCurrencyIdAsync("AUD");

        try
        {
            using var repriceResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/variants/{variant.Id}/prices",
                new { currencyId = audId, amount = 1.50m });
            Assert.Equal(HttpStatusCode.OK, repriceResponse.StatusCode);

            var (adminId, budgetBefore) = await GetMyAudBudgetAsync();

            using var saleResponse = await SellAsync(recipient.Id, 40m);
            Assert.Equal(HttpStatusCode.OK, saleResponse.StatusCode);
            var created = await ReadDataAsync<TransactionDto>(saleResponse);

            Assert.Equal("Pending", created.Status);
            Assert.Equal("Deposit", created.TransactionType);
            Assert.Equal("Pending", created.PaymentStatus);
            // 40 points at 1.50 AUD = 60.00 AUD, paid from the admin's own budget -- no method.
            Assert.Equal(40m, created.Quantity);
            Assert.Equal(1.50m, created.UnitPrice);
            Assert.Equal(60.00m, created.Amount);
            Assert.Equal("AUD", created.CurrencyCode);
            Assert.Equal("Budget", created.PaymentType);
            Assert.Null(created.PaymentMethodId);
            Assert.Equal("BackOfficeUser", created.PayerType);
            Assert.Equal(adminId, created.PayerId);
            // What was sold, as a snapshot of the catalogue.
            Assert.Equal("CREDIT", created.ProductCode);
            Assert.Equal("CREDIT", created.ProductTypeCode);
            Assert.Equal(variant.Code, created.VariantCode);
            Assert.Equal("POINT", created.UnitTypeCode);
            Assert.Empty(created.VariantAttributes);
            // From the admin's budget to the consumer's credits.
            Assert.Equal("BackOfficeUser", created.FromPartyType);
            Assert.Equal(adminId, created.FromPartyId);
            Assert.False(string.IsNullOrWhiteSpace(created.FromPartyFullName));
            Assert.Equal("Consumer", created.ToPartyType);
            Assert.Equal(recipient.Id, created.ToPartyId);
            // The opening entry is recorded, not just later changes.
            Assert.Single(created.Histories);

            // Pending: the PRICE (60 AUD) is held on the budget; the consumer has nothing yet.
            var (_, budgetHeld) = await GetMyAudBudgetAsync();
            Assert.Equal(budgetBefore.Balance, budgetHeld.Balance);
            Assert.Equal(budgetBefore.Reserved + 60.00m, budgetHeld.Reserved);
            Assert.Equal(0m, (await GetConsumerCreditAsync(recipient.Id)).Balance);

            using var getResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1/{created.Id}");
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            Assert.Equal(created.Id, (await ReadDataAsync<TransactionDto>(getResponse)).Id);

            // The party filter matches EITHER side.
            using var recipientListResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1?partyId={recipient.Id}&pageSize=500");
            Assert.Contains((await PaginatedData<TransactionDto>.ReadAsync(recipientListResponse)).Items, t => t.Id == created.Id);
            using var adminListResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1?partyId={adminId}&pageSize=500");
            var adminList = await PaginatedData<TransactionDto>.ReadAsync(adminListResponse);
            Assert.Contains(adminList.Items, t => t.Id == created.Id);

            // Pages of 25 at least, newest first: two consecutive pages don't overlap and together
            // hold what the filter matched, up to 50.
            using var firstPageResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1?partyId={adminId}&pageSize=25&pageNumber=1");
            using var secondPageResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1?partyId={adminId}&pageSize=25&pageNumber=2");
            var firstPage = await PaginatedData<TransactionDto>.ReadAsync(firstPageResponse);
            var secondPage = await PaginatedData<TransactionDto>.ReadAsync(secondPageResponse);
            Assert.Equal(adminList.TotalFilteredCount, firstPage.TotalFilteredCount);
            Assert.Equal(Math.Min(25, adminList.TotalFilteredCount), firstPage.Items.Count);
            Assert.Equal(Math.Clamp(adminList.TotalFilteredCount - 25, 0, 25), secondPage.Items.Count);
            Assert.Empty(firstPage.Items.Select(t => t.Id).Intersect(secondPage.Items.Select(t => t.Id)));
            Assert.Equal(firstPage.Items.OrderByDescending(t => t.CreatedDate).Select(t => t.Id), firstPage.Items.Select(t => t.Id));

            // Status narrows the party's transactions.
            using var pendingResponse = await SendAsync(HttpMethod.Get, $"/api/transactions/v1?partyId={recipient.Id}&status=Pending&pageSize=500");
            Assert.All((await PaginatedData<TransactionDto>.ReadAsync(pendingResponse)).Items, t => Assert.Equal("Pending", t.Status));

            // Not a legal move -- the history is an append-only account of what happened.
            using var backwardsResponse = await SetStatusAsync(created.Id, "Pending");
            Assert.Equal(HttpStatusCode.BadRequest, backwardsResponse.StatusCode);

            using var processingResponse = await SetStatusAsync(created.Id, "Processing");
            Assert.Equal(HttpStatusCode.OK, processingResponse.StatusCode);
            var processing = await ReadDataAsync<TransactionDto>(processingResponse);
            Assert.Equal("Processing", processing.Status);
            // Settlement is kept in step with the transaction.
            Assert.Equal("Processing", processing.PaymentStatus);
            Assert.Equal(2, processing.Histories.Count);

            // A snapshot, not a link: repricing again leaves the sale as it was made.
            using var secondRepriceResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/variants/{variant.Id}/prices",
                new { currencyId = audId, amount = 2.00m });
            Assert.Equal(HttpStatusCode.OK, secondRepriceResponse.StatusCode);

            using var completeResponse = await SetStatusAsync(created.Id, "Completed");
            Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
            var completed = await ReadDataAsync<TransactionDto>(completeResponse);
            Assert.Equal("Completed", completed.Status);
            Assert.Equal("Completed", completed.PaymentStatus);
            Assert.Equal(3, completed.Histories.Count);
            Assert.Equal(1.50m, completed.UnitPrice);
            Assert.Equal(60.00m, completed.Amount);

            // 60.00 AUD out of the admin's budget...
            var (_, budgetAfter) = await GetMyAudBudgetAsync();
            Assert.Equal(budgetBefore.Balance - 60.00m, budgetAfter.Balance);
            Assert.Equal(budgetBefore.Reserved, budgetAfter.Reserved);
            var outgoing = Assert.Single(await GetMyBudgetHistoryAsync(), h => h.TransactionId == created.Id);
            Assert.Equal("Outgoing", outgoing.TransactionType);
            Assert.Equal("AUD", outgoing.CurrencyCode);
            Assert.Equal(60.00m, outgoing.Amount);
            Assert.Equal(budgetAfter.Balance, outgoing.BalanceAfter);

            // ...and 40 CREDITS into the consumer's, both ledger rows pointing at the same transaction.
            Assert.Equal(40m, (await GetConsumerCreditAsync(recipient.Id)).Balance);
            var incoming = Assert.Single(await GetConsumerCreditHistoryAsync(recipient.Id), h => h.TransactionId == created.Id);
            Assert.Equal("Incoming", incoming.TransactionType);
            Assert.Equal(40m, incoming.BalanceAfter);

            // Completed is final.
            using var cancelCompletedResponse = await SetStatusAsync(created.Id, "Cancelled");
            Assert.Equal(HttpStatusCode.BadRequest, cancelCompletedResponse.StatusCode);
        }
        finally
        {
            using var restore = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/variants/{variant.Id}/prices",
                new { currencyId = audId, amount = originalPrice });
        }
    }

    [Fact]
    public async Task A_sale_is_refused_for_unknown_inputs_and_a_back_office_account_is_never_deposited_into_here()
    {
        var recipient = await CreateConsumerAsync("rejected");
        var (adminId, budgetBefore) = await GetMyAudBudgetAsync();
        var (otherAdminId, _) = await _fx.CreateAndLoginBackOfficeUserAsync("Admin", "E2E Other Admin");

        // No admin-to-admin top-up, nor a deposit into one's own budget here: only a budget's owner
        // deposits into it, through the budgets API.
        using var topUpResponse = await SendAsync(HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "BackOfficeUser", toPartyId = otherAdminId, points = 10m
        });
        Assert.Equal(HttpStatusCode.BadRequest, topUpResponse.StatusCode);
        Assert.Contains("owner", await ReadMessageAsync(topUpResponse));
        using var selfResponse = await SendAsync(HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "BackOfficeUser", toPartyId = adminId, points = 10m
        });
        Assert.Equal(HttpStatusCode.BadRequest, selfResponse.StatusCode);

        // The admin says which of their budget's currencies pays.
        using var noCurrencyResponse = await SendAsync(HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "Consumer", toPartyId = recipient.Id, points = 5m
        });
        Assert.Equal(HttpStatusCode.BadRequest, noCurrencyResponse.StatusCode);

        // Points are whole and positive.
        using var zeroPointsResponse = await SellAsync(recipient.Id, 0m);
        Assert.Equal(HttpStatusCode.BadRequest, zeroPointsResponse.StatusCode);
        using var fractionalPointsResponse = await SellAsync(recipient.Id, 2.5m);
        Assert.Equal(HttpStatusCode.BadRequest, fractionalPointsResponse.StatusCode);

        // Only a variant of the Credit product that is on sale.
        using var unknownVariantResponse = await SellAsync(recipient.Id, 5m, Guid.NewGuid());
        Assert.Equal(HttpStatusCode.BadRequest, unknownVariantResponse.StatusCode);
        Assert.Contains("not on sale", await ReadMessageAsync(unknownVariantResponse));

        using var unknownConsumerResponse = await SellAsync(Guid.NewGuid(), 10m);
        Assert.Equal(HttpStatusCode.NotFound, unknownConsumerResponse.StatusCode);

        // None of the rejections held anything.
        Assert.Equal(budgetBefore.Reserved, (await GetMyAudBudgetAsync()).Balance.Reserved);
    }

    [Fact]
    public async Task A_sale_is_refused_when_the_admins_budget_cannot_cover_its_price_and_nothing_is_held()
    {
        var recipient = await CreateConsumerAsync("too-much");
        var (_, before) = await GetMyAudBudgetAsync();

        // At 1.00 AUD a point, one point more than the budget has available.
        using var tooMuchResponse = await SellAsync(recipient.Id, decimal.Floor(before.Available) + 1m);
        Assert.Equal(HttpStatusCode.BadRequest, tooMuchResponse.StatusCode);
        Assert.Contains("budget", await ReadMessageAsync(tooMuchResponse));

        var (_, after) = await GetMyAudBudgetAsync();
        Assert.Equal(before.Balance, after.Balance);
        Assert.Equal(before.Reserved, after.Reserved);

        // A budget holding only another currency can't pay an AUD sale: nothing converts between them.
        var (_, token) = await _fx.CreateAndLoginBackOfficeUserAsync("Admin", "E2E USD Admin");
        using var addUsdResponse = await SendAsAsync(token, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "USD" });
        Assert.Equal(HttpStatusCode.OK, addUsdResponse.StatusCode);
        using var audSaleResponse = await SendAsAsync(token, HttpMethod.Post, "/api/transactions/v1/deposit",
            new { toPartyType = "Consumer", toPartyId = recipient.Id, currencyCode = "AUD", points = 1m });
        Assert.Equal(HttpStatusCode.BadRequest, audSaleResponse.StatusCode);
    }

    // Prices the SEEDED Credit variant in USD as well, and always stops selling it in USD afterwards --
    // its AUD price, which the rest of the suite sells at, is never touched.
    [Fact]
    public async Task A_sale_in_another_currency_pays_that_currencys_price_from_that_currencys_budget_balance()
    {
        var recipient = await CreateConsumerAsync("usd-sale");
        var credit = await GetCreditProductAsync();
        var variant = Assert.Single(credit.Variants, v => v.IsDefault);
        var audPrice = variant.PriceIn("AUD")!.Value;
        var usdId = await GetCurrencyIdAsync("USD");

        // An admin whose budget holds USD only: their own deposit, completed by the seeded admin.
        var (sellerId, sellerToken) = await _fx.CreateAndLoginBackOfficeUserAsync("Admin", "E2E USD Seller");
        using var addUsdResponse = await SendAsAsync(sellerToken, HttpMethod.Post, "/api/budgets/v1/mine/currencies", new { currencyCode = "USD" });
        Assert.Equal(HttpStatusCode.OK, addUsdResponse.StatusCode);
        using var methodResponse = await SendAsAsync(sellerToken, HttpMethod.Post, "/api/budgets/v1/mine/payment-methods",
            new { paymentType = "BankTransfer", displayName = "E2E USD Account" });
        var method = await ReadDataAsync<PaymentMethodDto>(methodResponse);
        using var depositResponse = await SendAsAsync(sellerToken, HttpMethod.Post, "/api/budgets/v1/mine/deposits",
            new { currencyCode = "USD", amount = 100m, paymentMethodId = method.Id });
        Assert.Equal(HttpStatusCode.OK, depositResponse.StatusCode);
        using var depositCompleteResponse = await SetStatusAsync((await ReadDataAsync<TransactionDto>(depositResponse)).Id, "Completed");
        Assert.Equal(HttpStatusCode.OK, depositCompleteResponse.StatusCode);

        try
        {
            // Not priced in USD yet, so not on sale in it.
            using var unpricedResponse = await SendAsAsync(sellerToken, HttpMethod.Post, "/api/transactions/v1/deposit",
                new { toPartyType = "Consumer", toPartyId = recipient.Id, currencyCode = "USD", points = 10m });
            Assert.Equal(HttpStatusCode.BadRequest, unpricedResponse.StatusCode);
            Assert.Contains("not on sale in USD", await ReadMessageAsync(unpricedResponse));

            // A USD price of its own -- the AUD one stays as it was.
            using var priceResponse = await SendAsync(HttpMethod.Post, $"/api/products/v1/{credit.Id}/variants/{variant.Id}/prices",
                new { currencyId = usdId, amount = 0.70m });
            Assert.Equal(HttpStatusCode.OK, priceResponse.StatusCode);
            var priced = Assert.Single((await ReadDataAsync<CatalogueProductDto>(priceResponse)).Variants, v => v.Id == variant.Id);
            Assert.Equal(audPrice, priced.PriceIn("AUD"));
            Assert.Equal(0.70m, priced.PriceIn("USD"));

            // 50 points at 0.70 USD = 35.00 USD, held on the seller's USD balance.
            using var saleResponse = await SendAsAsync(sellerToken, HttpMethod.Post, "/api/transactions/v1/deposit",
                new { toPartyType = "Consumer", toPartyId = recipient.Id, currencyCode = "usd", points = 50m });
            Assert.Equal(HttpStatusCode.OK, saleResponse.StatusCode);
            var sale = await ReadDataAsync<TransactionDto>(saleResponse);
            Assert.Equal("USD", sale.CurrencyCode);
            Assert.Equal(0.70m, sale.UnitPrice);
            Assert.Equal(35.00m, sale.Amount);
            Assert.Equal(50m, sale.Quantity);
            Assert.Equal("Budget", sale.PaymentType);
            Assert.Equal(sellerId, sale.FromPartyId);
            var held = await GetBudgetBalanceAsync(sellerToken, "USD");
            Assert.Equal(100m, held.Balance);
            Assert.Equal(35.00m, held.Reserved);

            // Completed: 35 USD out of the budget, 50 CREDITS to the consumer.
            using var completeResponse = await SetStatusAsync(sale.Id, "Completed");
            Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);
            var settled = await GetBudgetBalanceAsync(sellerToken, "USD");
            Assert.Equal(65.00m, settled.Balance);
            Assert.Equal(0m, settled.Reserved);
            Assert.Equal(50m, (await GetConsumerCreditAsync(recipient.Id)).Balance);
        }
        finally
        {
            using var stopUsd = await SendAsync(HttpMethod.Delete, $"/api/products/v1/{credit.Id}/variants/{variant.Id}/prices/{usdId}");
        }
    }

    [Fact]
    public async Task Cancelling_releases_the_hold_without_moving_anything_and_is_final()
    {
        var recipient = await CreateConsumerAsync("cancelled");
        var (_, budgetBefore) = await GetMyAudBudgetAsync();

        using var saleResponse = await SellAsync(recipient.Id, 30m);
        var created = await ReadDataAsync<TransactionDto>(saleResponse);
        Assert.Equal(budgetBefore.Reserved + created.Amount, (await GetMyAudBudgetAsync()).Balance.Reserved);

        // Cancelled is reachable from Processing too, not only from Pending.
        using var processingResponse = await SetStatusAsync(created.Id, "Processing");
        Assert.Equal(HttpStatusCode.OK, processingResponse.StatusCode);

        using var cancelResponse = await SetStatusAsync(created.Id, "Cancelled");
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        var cancelled = await ReadDataAsync<TransactionDto>(cancelResponse);
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal("Cancelled", cancelled.PaymentStatus);

        // The hold is given back and nothing moved on either side.
        var (_, budgetAfter) = await GetMyAudBudgetAsync();
        Assert.Equal(budgetBefore.Balance, budgetAfter.Balance);
        Assert.Equal(budgetBefore.Reserved, budgetAfter.Reserved);
        Assert.DoesNotContain(await GetMyBudgetHistoryAsync(), h => h.TransactionId == created.Id);
        Assert.Equal(0m, (await GetConsumerCreditAsync(recipient.Id)).Balance);

        // Cancelled is final: it can't be completed afterwards.
        using var completeResponse = await SetStatusAsync(created.Id, "Completed");
        Assert.Equal(HttpStatusCode.BadRequest, completeResponse.StatusCode);
    }

    [Fact]
    public async Task Mine_returns_the_callers_own_methods()
    {
        var adminMethod = await CreateAdminPaymentMethodAsync();
        var (adminId, _) = await GetMyAudBudgetAsync();

        using var mineResponse = await SendAsync(HttpMethod.Get, "/api/paymentmethods/v1/mine?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, mineResponse.StatusCode);
        var mine = (await PaginatedData<PaymentMethodDto>.ReadAsync(mineResponse)).Items;
        Assert.Contains(mine, m => m.Id == adminMethod.Id);
        Assert.All(mine, m =>
        {
            Assert.Equal("BackOfficeUser", m.OwnerType);
            Assert.Equal(adminId, m.OwnerId);
        });
    }

    // A consumer's own methods are for buying credits themselves on the PublicSite. And "Budget" is
    // how an admin pays from their own budget, never a method anyone can hold.
    [Fact]
    public async Task Admins_manage_consumers_methods_and_no_method_can_be_a_budget()
    {
        var owner = await CreateConsumerAsync("pm-owner");

        using var createResponse = await SendAsync(HttpMethod.Post, "/api/paymentmethods/v1", new
        {
            ownerType = "Consumer",
            consumerId = owner.Id,
            paymentType = "CreditCard",
            displayName = "E2E Consumer Card"
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var consumerMethod = await ReadDataAsync<PaymentMethodDto>(createResponse);
        Assert.Equal("Consumer", consumerMethod.OwnerType);
        Assert.Equal(owner.Id, consumerMethod.OwnerId);

        using var listResponse = await SendAsync(HttpMethod.Get, $"/api/paymentmethods/v1/consumers/{owner.Id}?pageSize=500");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.Contains((await PaginatedData<PaymentMethodDto>.ReadAsync(listResponse)).Items, m => m.Id == consumerMethod.Id);

        // Not one of the caller's own.
        using var mineResponse = await SendAsync(HttpMethod.Get, "/api/paymentmethods/v1/mine?pageSize=500");
        Assert.DoesNotContain((await PaginatedData<PaymentMethodDto>.ReadAsync(mineResponse)).Items, m => m.Id == consumerMethod.Id);

        using var unknownConsumerResponse = await SendAsync(HttpMethod.Post, "/api/paymentmethods/v1", new
        {
            ownerType = "Consumer",
            consumerId = Guid.NewGuid(),
            paymentType = "Cash",
            displayName = "E2E Nobody's"
        });
        Assert.Equal(HttpStatusCode.NotFound, unknownConsumerResponse.StatusCode);

        foreach (var ownerType in new[] { "Consumer", "BackOfficeUser" })
        {
            using var budgetMethodResponse = await SendAsync(HttpMethod.Post, "/api/paymentmethods/v1", new
            {
                ownerType,
                consumerId = owner.Id,
                paymentType = "Budget",
                displayName = "E2E Budget"
            });
            Assert.Equal(HttpStatusCode.BadRequest, budgetMethodResponse.StatusCode);
        }

        using var deleteResponse = await SendAsync(HttpMethod.Delete, $"/api/paymentmethods/v1/{consumerMethod.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
    }

    // An admin can't attribute a method to anyone but themselves, which is also why "spending
    // another admin's method" has no reachable HTTP path to test.
    [Fact]
    public async Task Creating_a_backoffice_owned_method_ignores_a_supplied_consumer_id()
    {
        var someoneElse = await CreateConsumerAsync("ignored-owner");
        var (adminId, _) = await GetMyAudBudgetAsync();

        using var response = await SendAsync(HttpMethod.Post, "/api/paymentmethods/v1", new
        {
            ownerType = "BackOfficeUser",
            consumerId = someoneElse.Id,
            paymentType = "CreditPoint",
            displayName = "E2E Attributed To Caller"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var created = await ReadDataAsync<PaymentMethodDto>(response);

        Assert.Equal("BackOfficeUser", created.OwnerType);
        Assert.Equal(adminId, created.OwnerId);
    }

    // ── Shared plumbing ────────────────────────────────────────────────────

    private async Task<ConsumerDto> CreateConsumerAsync(string prefix)
    {
        var email = $"e2e-txn-{prefix}-{Guid.NewGuid():N}@example.com";
        using var response = await SendAsync(HttpMethod.Post, "/api/consumers/v1", new
        {
            email,
            userName = email,
            fullName = $"E2E Transaction {prefix}",
            password = "E2ePassw0rd!"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<ConsumerDto>(response);
    }

    private async Task<PaymentMethodDto> CreateAdminPaymentMethodAsync()
    {
        using var response = await SendAsync(HttpMethod.Post, "/api/paymentmethods/v1", new
        {
            ownerType = "BackOfficeUser",
            paymentType = "BankTransfer",
            displayName = "E2E Admin Account"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadDataAsync<PaymentMethodDto>(response);
    }

    private async Task<CatalogueProductDto> GetCreditProductAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/products/v1?pageSize=500");
        return Assert.Single((await PaginatedData<CatalogueProductDto>.ReadAsync(response)).Items, p => p.Code == "CREDIT");
    }

    // A credit sale, paid from the calling admin's AUD budget; variantId null sells the Credit
    // product's default variant.
    private Task<HttpResponseMessage> SellAsync(Guid consumerId, decimal points, Guid? variantId = null)
        => SendAsync(HttpMethod.Post, "/api/transactions/v1/deposit", new
        {
            toPartyType = "Consumer",
            toPartyId = consumerId,
            variantId,
            currencyCode = "AUD",
            points
        });

    private async Task<Guid> GetCurrencyIdAsync(string code)
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/currencies/v1?pageSize=500");
        return Assert.Single((await PaginatedData<CatalogueCurrencyDto>.ReadAsync(response)).Items, c => c.Code == code).Id;
    }

    private async Task<BudgetBalanceDto> GetBudgetBalanceAsync(string token, string currencyCode)
    {
        using var response = await SendAsAsync(token, HttpMethod.Get, "/api/budgets/v1/mine");
        return Assert.Single((await ReadDataAsync<BudgetDto>(response)).Balances, b => b.CurrencyCode == currencyCode);
    }

    private Task<HttpResponseMessage> SendAsAsync(string token, HttpMethod method, string path, object? body = null)
    {
        var request = NewAuthorizedRequest(method, path, token);
        return _fx.BackOfficeApi.SendAsync(body is null ? request : WithBody(request, body));
    }

    private Task<HttpResponseMessage> SetStatusAsync(Guid transactionId, string status)
        => SendAsync(HttpMethod.Put, $"/api/transactions/v1/{transactionId}/status", new { status });

    private async Task<ConsumerCreditDto> GetConsumerCreditAsync(Guid consumerId)
    {
        using var response = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{consumerId}/credits");
        return await ReadDataAsync<ConsumerCreditDto>(response);
    }

    private async Task<List<ConsumerCreditHistoryDto>> GetConsumerCreditHistoryAsync(Guid consumerId)
    {
        using var response = await SendAsync(HttpMethod.Get, $"/api/consumers/v1/{consumerId}/credits/history?pageSize=500");
        return (await PaginatedData<ConsumerCreditHistoryDto>.ReadAsync(response)).Items;
    }

    // The calling admin's budget balance in AUD -- the Credit product's currency, what a sale pays in.
    private async Task<(Guid OwnerId, BudgetBalanceDto Balance)> GetMyAudBudgetAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/budgets/v1/mine");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var budget = await ReadDataAsync<BudgetDto>(response);
        return (budget.OwnerId, Assert.Single(budget.Balances, b => b.CurrencyCode == "AUD"));
    }

    private async Task<List<BudgetHistoryDto>> GetMyBudgetHistoryAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/budgets/v1/mine/history?pageSize=500");
        return (await PaginatedData<BudgetHistoryDto>.ReadAsync(response)).Items;
    }

    private static HttpRequestMessage WithBody(HttpRequestMessage request, object body)
    {
        request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        return request;
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
        => (await ApiProblem.ReadAsync(response)).Messages;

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

internal sealed class PaymentMethodDto
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string OwnerType { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

internal sealed class TransactionDto
{
    public Guid Id { get; set; }
    public DateTime CreatedDate { get; set; }
    public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
    // All null for value from outside the system: an owner's budget deposit, a consumer's own money.
    public Guid? FromPartyId { get; set; }
    public string? FromPartyType { get; set; }
    public string? FromPartyFullName { get; set; }
    // All null for a purchase: the credits it spends are consumed.
    public Guid? ToPartyId { get; set; }
    public string? ToPartyType { get; set; }
    public string? ToPartyFullName { get; set; }
    public string ReferenceEntityType { get; set; } = string.Empty;
    public Guid? ReferenceEntityId { get; set; }
    // The internal currency (CREDIT) for an estimation purchase, a real one (AUD, USD) for a credit sale
    // or a budget deposit.
    public string? CurrencyCode { get; set; }
    // A snapshot of what was sold; all null for a budget deposit.
    public string? ProductCode { get; set; }
    public string? ProductName { get; set; }
    public string? ProductTypeCode { get; set; }
    public string? VariantCode { get; set; }
    public string? VariantName { get; set; }
    public List<TransactionVariantAttributeDto> VariantAttributes { get; set; } = [];
    public string? UnitTypeCode { get; set; }
    public string? UnitTypeName { get; set; }
    public decimal? UnitPrice { get; set; }
    // "Budget" when paid from an admin's own budget (then no PaymentMethodId), otherwise the method's type.
    public string? PaymentType { get; set; }
    public Guid? PaymentMethodId { get; set; }
    public string? PaymentStatus { get; set; }
    public Guid? PayerId { get; set; }
    public string? PayerType { get; set; }
    public List<TransactionHistoryDto> Histories { get; set; } = [];
}

internal sealed class TransactionVariantAttributeDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

internal sealed class TransactionHistoryDto
{
    public string Status { get; set; } = string.Empty;
    public string TransactionType { get; set; } = string.Empty;
}
