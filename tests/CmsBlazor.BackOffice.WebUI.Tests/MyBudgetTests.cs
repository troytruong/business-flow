using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Bunit;
using Bunit.TestDoubles;
using CmsBlazor.BackOffice.WebUI.Components.Pages;
using CmsBlazor.BackOffice.WebUI.Models;
using CmsBlazor.BackOffice.WebUI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.BackOffice.WebUI.Tests;

// The My Budget page: a balance per currency the owner has added, adding and removing currencies, the
// owner's own deposit, and completing a deposit being an administrator's call.
public sealed class MyBudgetTests : TestContext
{
    private static readonly Guid MethodId = Guid.Parse("90000000-0000-0000-0000-000000000001");
    private static readonly Guid PendingDepositId = Guid.Parse("90000000-0000-0000-0000-000000000002");

    private readonly FakeBudgetApi _api = new();

    public MyBudgetTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var authContext = this.AddTestAuthorization();
        authContext.SetAuthorized("Test Editor");
        authContext.SetClaims(new Claim(AdminClaimTypes.AccessToken, "fake-token"));

        var httpClient = new HttpClient(_api) { BaseAddress = new Uri("http://backoffice-api.test") };
        Services.AddSingleton(new BackOfficeApiClient(httpClient));
        Services.AddScoped<CurrentAdminAccessor>();
    }

    [Fact]
    public async Task Shows_a_balance_per_currency_and_a_deposit_posts_the_chosen_currency_amount_and_method()
    {
        var cut = RenderComponent<MyBudget>();
        cut.WaitForState(() => cut.Markup.Contains("Balances"));

        var rows = cut.FindAll("table.data-table").First().QuerySelectorAll("tbody tr");
        Assert.Contains("AUD", rows[0].TextContent);
        Assert.Contains("250.00 AUD", rows[0].TextContent);
        Assert.Contains("USD", rows[1].TextContent);
        Assert.Contains("0.00 USD", rows[1].TextContent);

        await cut.InvokeAsync(() => Field(cut, "Currency").Change("USD"));
        await cut.InvokeAsync(() => Field(cut, "Amount").Change("1000"));
        await cut.InvokeAsync(() => cut.FindAll("button").First(b => b.TextContent.Trim() == "Create pending deposit").Click());

        cut.WaitForState(() => cut.Markup.Contains("counts once an administrator completes it"));
        var post = Assert.Single(_api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/budgets/v1/mine/deposits").Json;
        Assert.Equal("USD", post.GetProperty("currencyCode").GetString());
        Assert.Equal(1000m, post.GetProperty("amount").GetDecimal());
        Assert.Equal(MethodId, post.GetProperty("paymentMethodId").GetGuid());
    }

    [Fact]
    public async Task Completing_a_deposit_without_being_an_admin_says_only_an_admin_can()
    {
        var cut = RenderComponent<MyBudget>();
        cut.WaitForState(() => cut.Markup.Contains("My deposits"));

        await cut.InvokeAsync(() => cut.FindAll("button").First(b => b.TextContent.Trim() == "Mark Completed").Click());

        cut.WaitForState(() => cut.Markup.Contains("Only an administrator can complete or cancel a deposit."));
        Assert.Single(_api.Requests, r => r.Method == HttpMethod.Put && r.Path == $"/api/transactions/v1/{PendingDepositId}/status");
    }

    [Fact]
    public async Task Adding_a_currency_posts_it_and_an_empty_one_can_be_removed()
    {
        var cut = RenderComponent<MyBudget>();
        cut.WaitForState(() => cut.Markup.Contains("Balances"));

        // Only what the budget doesn't hold yet is offered; only an empty currency can be removed.
        var offered = Field(cut, "Add a currency").QuerySelectorAll("option").Select(o => o.GetAttribute("value")).ToList();
        Assert.Equal(["EUR"], offered);
        var rows = cut.FindAll("table.data-table").First().QuerySelectorAll("tbody tr");
        Assert.DoesNotContain(rows[0].QuerySelectorAll("button"), b => b.TextContent.Trim() == "Remove");
        Assert.Contains(rows[1].QuerySelectorAll("button"), b => b.TextContent.Trim() == "Remove");

        await cut.InvokeAsync(() => cut.FindAll("button").First(b => b.TextContent.Trim() == "Add currency").Click());

        cut.WaitForState(() => cut.Markup.Contains("EUR added to your budget."));
        var post = Assert.Single(_api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/budgets/v1/mine/currencies").Json;
        Assert.Equal("EUR", post.GetProperty("currencyCode").GetString());
        Assert.Contains("0.00 EUR", cut.FindAll("table.data-table").First().TextContent);

        await cut.InvokeAsync(() => cut.FindAll("table.data-table").First().QuerySelectorAll("tbody tr")
            .First(r => r.TextContent.Contains("USD")).QuerySelectorAll("button").First(b => b.TextContent.Trim() == "Remove").Click());

        cut.WaitForState(() => cut.Markup.Contains("USD removed from your budget."));
        Assert.Single(_api.Requests, r => r.Method == HttpMethod.Delete && r.Path == "/api/budgets/v1/mine/currencies/USD");
        Assert.DoesNotContain("USD", cut.FindAll("table.data-table").First().TextContent);
    }

    [Fact]
    public void A_budget_holding_no_currencies_asks_for_one_before_a_deposit()
    {
        _api.Balances.Clear();

        var cut = RenderComponent<MyBudget>();
        cut.WaitForState(() => cut.Markup.Contains("Balances"));

        Assert.Contains("Your budget holds no currencies yet", cut.Markup);
        Assert.Contains("Add a currency to your budget to deposit into it.", cut.Markup);
        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent.Trim() == "Create pending deposit");
    }

    private static AngleSharp.Dom.IElement Field(IRenderedFragment cut, string label)
        => cut.FindAll(".form-field").First(f => f.QuerySelector("label")?.TextContent.Trim() == label).QuerySelector("input, select")!;

    private sealed class FakeBudgetApi : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        // What the budget holds right now -- adding and removing a currency change it.
        public List<BudgetBalanceDto> Balances { get; } =
        [
            new() { CurrencyCode = "AUD", CurrencyIsActive = true, Balance = 250m, Available = 250m },
            new() { CurrencyCode = "USD", CurrencyIsActive = true, CanRemove = true }
        ];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(request.Method, path, body));

            if (request.Method == HttpMethod.Post && path == "/api/budgets/v1/mine/currencies")
            {
                Balances.Add(new() { CurrencyCode = "EUR", CurrencyIsActive = true, CanRemove = true });
                return Json(new BudgetDto { Balances = Balances });
            }

            if (request.Method == HttpMethod.Delete && path.StartsWith("/api/budgets/v1/mine/currencies/"))
            {
                Balances.RemoveAll(b => b.CurrencyCode == path.Split('/').Last());
                return Json(new BudgetDto { Balances = Balances });
            }

            if (request.Method == HttpMethod.Post && path == "/api/budgets/v1/mine/deposits")
            {
                return Json(new TransactionDto { Id = Guid.NewGuid(), Status = "Pending", TransactionType = "Deposit", Amount = 1000m, CurrencyCode = "USD" });
            }

            // The caller is not an admin: the API refuses to let them complete their own deposit.
            if (request.Method == HttpMethod.Put && path.StartsWith("/api/transactions/v1/"))
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            return path switch
            {
                "/api/budgets/v1/mine" => Json(new BudgetDto { Balances = Balances }),
                "/api/budgets/v1/currencies" => Page(new List<CurrencyDto>
                {
                    new() { Code = "AUD", Name = "Australian dollar", IsActive = true },
                    new() { Code = "EUR", Name = "Euro", IsActive = true },
                    new() { Code = "USD", Name = "US dollar", IsActive = true }
                }),
                "/api/budgets/v1/mine/deposits" => Page(new List<TransactionDto>
                {
                    new() { Id = PendingDepositId, Status = "Pending", TransactionType = "Deposit", Amount = 250m, CurrencyCode = "AUD", PaymentType = "BankTransfer" }
                }),
                "/api/budgets/v1/mine/history" => Page(new List<BudgetHistoryDto>()),
                "/api/budgets/v1/mine/payment-methods" => Page(new List<PaymentMethodDto>
                {
                    new() { Id = MethodId, OwnerType = "BackOfficeUser", PaymentType = "BankTransfer", Status = "Active", DisplayName = "Company account" }
                }),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound)
            };
        }

        private static HttpResponseMessage Json<T>(T data)
            => new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new ApiResponse<T> { Success = true, Data = data }, options: JsonDefaults.Options)
            };

        // A list endpoint answers a page, not a bare list.
        private static HttpResponseMessage Page<T>(IEnumerable<T> items)
        {
            var list = items.ToList();
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(
                    new PaginatedApiResponse<T> { Success = true, Data = new PaginatedData<T> { Items = list, TotalCount = list.Count, TotalFilteredCount = list.Count } },
                    options: JsonDefaults.Options)
            };
        }
    }
}
