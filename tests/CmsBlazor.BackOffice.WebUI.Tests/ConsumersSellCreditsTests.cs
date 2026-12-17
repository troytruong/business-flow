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

// The consumer detail's "Sell credits" card: an admin sells points of a Credit variant to any
// consumer, paid from the admin's own budget in the currency they pick -- the variant's price in that
// currency (AUD 1.50 or USD 1.00 here, each set on its own). There is no manual credit adjustment.
public sealed class ConsumersSellCreditsTests : TestContext
{
    private static readonly Guid ConsumerId = Guid.Parse("70000000-0000-0000-0000-000000000001");
    private static readonly Guid CreditProductId = Guid.Parse("50000000-0000-0000-0000-000000000002");
    private static readonly Guid CreditStandardId = Guid.Parse("60000000-0000-0000-0000-000000000002");

    private readonly FakeConsumersApi _api = new();

    public ConsumersSellCreditsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        var authContext = this.AddTestAuthorization();
        authContext.SetAuthorized("Test Admin");
        authContext.SetClaims(new Claim(AdminClaimTypes.AccessToken, "fake-admin-token"));

        var httpClient = new HttpClient(_api) { BaseAddress = new Uri("http://backoffice-api.test") };
        Services.AddSingleton(new BackOfficeApiClient(httpClient));
        Services.AddScoped<CurrentAdminAccessor>();
    }

    [Fact]
    public async Task Selling_credits_to_a_consumer_without_payment_methods_posts_the_variant_and_points_paid_from_the_admins_budget()
    {
        var cut = await OpenConsumerAsync();

        // Credits only change through transactions: no adjustment form, and no consumer payment
        // method to choose -- the sale is paid from the admin's AUD budget.
        Assert.DoesNotContain("Adjust credits", cut.Markup);
        Assert.DoesNotContain(cut.FindAll(".form-field label"), l => l.TextContent.Contains("pays with"));
        Assert.Contains("Paid from your AUD budget", cut.Markup);

        await cut.InvokeAsync(() => Points(cut).Change("20"));
        var priceLine = System.Text.RegularExpressions.Regex.Replace(
            cut.FindAll("p").First(p => p.TextContent.Contains("per Point")).TextContent, @"\s+", " ");
        Assert.Contains("1.50 AUD per Point", priceLine);
        Assert.Contains("sale value 30.00 AUD", priceLine);

        await cut.InvokeAsync(() => cut.FindAll("button").First(b => b.TextContent.Trim() == "Create pending sale").Click());
        cut.WaitForState(() => cut.Markup.Contains("Created a pending sale of 20 credits"));

        var post = Assert.Single(_api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/transactions/v1/deposit").Json;
        Assert.Equal("Consumer", post.GetProperty("toPartyType").GetString());
        Assert.Equal(ConsumerId, post.GetProperty("toPartyId").GetGuid());
        Assert.False(post.TryGetProperty("paymentMethodId", out _));
        Assert.Equal(CreditStandardId, post.GetProperty("variantId").GetGuid());
        Assert.Equal("AUD", post.GetProperty("currencyCode").GetString());
        Assert.Equal(20m, post.GetProperty("points").GetDecimal());
    }

    [Fact]
    public async Task Paying_in_another_currency_uses_that_currencys_price_and_budget_balance()
    {
        var cut = await OpenConsumerAsync();

        // Only the currencies the variant is priced in are offered -- never credits.
        var offered = PaidIn(cut).QuerySelectorAll("option").Select(o => o.GetAttribute("value")).ToList();
        Assert.Equal(["AUD", "USD"], offered);

        await cut.InvokeAsync(() => PaidIn(cut).Change("USD"));
        await cut.InvokeAsync(() => Points(cut).Change("150"));
        Assert.Contains("Paid from your USD budget", cut.Markup);
        Assert.Contains("1.00 USD per Point", cut.Markup);
        // 150 USD against 5,000 USD available -- the AUD balance doesn't matter.
        var button = cut.FindAll("button").First(b => b.TextContent.Trim() == "Create pending sale");
        Assert.False(button.HasAttribute("disabled"));

        await cut.InvokeAsync(() => button.Click());
        cut.WaitForState(() => cut.Markup.Contains("Created a pending sale"));
        var post = Assert.Single(_api.Requests, r => r.Method == HttpMethod.Post && r.Path == "/api/transactions/v1/deposit").Json;
        Assert.Equal("USD", post.GetProperty("currencyCode").GetString());
    }

    [Fact]
    public async Task A_sale_costing_more_than_the_admins_budget_has_available_is_not_offered()
    {
        var cut = await OpenConsumerAsync();

        await cut.InvokeAsync(() => Points(cut).Change("150"));

        Assert.True(cut.FindAll("button").First(b => b.TextContent.Trim() == "Create pending sale").HasAttribute("disabled"));
        // 150 points at 1.50 AUD = 225 AUD, against 100 AUD available.
        Assert.Contains("costs more than your budget has available", cut.Markup);
    }

    [Fact]
    public async Task An_admin_whose_budget_does_not_hold_the_sale_currency_is_told_to_add_it()
    {
        _api.BudgetHoldsAud = false;

        var cut = await OpenConsumerAsync();
        // Held currencies are preferred, so USD comes up first; AUD has to be picked.
        Assert.Equal("USD", PaidIn(cut).GetAttribute("value"));
        await cut.InvokeAsync(() => PaidIn(cut).Change("AUD"));

        Assert.Contains("which you haven't added yet", cut.Markup);
        Assert.Contains(cut.FindAll("a"), a => a.GetAttribute("href") == "/budget");
        await cut.InvokeAsync(() => Points(cut).Change("1"));
        Assert.True(cut.FindAll("button").First(b => b.TextContent.Trim() == "Create pending sale").HasAttribute("disabled"));
    }

    private async Task<IRenderedComponent<Consumers>> OpenConsumerAsync()
    {
        var cut = RenderComponent<Consumers>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 1);
        await cut.InvokeAsync(() => cut.FindAll("button").First(b => b.TextContent.Trim() == "View").Click());
        cut.WaitForState(() => cut.Markup.Contains("Create pending sale"));
        return cut;
    }

    private static AngleSharp.Dom.IElement PaidIn(IRenderedFragment cut)
        => cut.FindAll(".form-field").First(f => f.QuerySelector("label")?.TextContent.Trim() == "Paid in").QuerySelector("select")!;

    private static AngleSharp.Dom.IElement Points(IRenderedFragment cut)
        => cut.FindAll(".form-field").First(f => f.QuerySelector("label")?.TextContent.Trim() == "Points").QuerySelector("input")!;

    private sealed class FakeConsumersApi : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        // False: the admin's budget holds only USD -- they never added AUD, the Credit product's currency.
        public bool BudgetHoldsAud { get; set; } = true;

        private static readonly ConsumerDto Consumer = new()
        {
            Id = ConsumerId, ClientId = "C-0001", FullName = "Casey Consumer", Email = "casey@example.com", UserName = "casey@example.com", Role = "NDISParticipant"
        };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(request.Method, path, body));

            if (request.Method == HttpMethod.Post && path == "/api/transactions/v1/deposit")
            {
                return Json(new TransactionDto { Id = Guid.NewGuid(), Quantity = 20m, Amount = 30m, CurrencyCode = "AUD", Status = "Pending", TransactionType = "Deposit" });
            }

            return path switch
            {
                "/api/consumers/v1" => Paginated(Consumer),
                _ when path == $"/api/consumers/v1/{ConsumerId}" => Json(Consumer),
                _ when path == $"/api/consumers/v1/{ConsumerId}/credits" => Json(new ConsumerCreditDto { ConsumerId = ConsumerId }),
                // This consumer has no payment methods at all -- an admin can still sell to them.
                _ when path == $"/api/paymentmethods/v1/consumers/{ConsumerId}" => Page(new List<PaymentMethodDto>()),
                "/api/budgets/v1/mine" => Json(new BudgetDto
                {
                    Balances = BudgetHoldsAud
                        ?
                        [
                            new() { CurrencyCode = "AUD", CurrencyIsActive = true, Balance = 100m, Available = 100m },
                            new() { CurrencyCode = "USD", CurrencyIsActive = true, Balance = 5000m, Available = 5000m }
                        ]
                        : [new() { CurrencyCode = "USD", CurrencyIsActive = true, Balance = 5000m, Available = 5000m }]
                }),
                "/api/currencies/v1" => Page(new List<CurrencyDto>
                {
                    new() { Code = "CREDIT", Symbol = "CR", DecimalPlaces = 2, IsInternal = true, IsActive = true },
                    new() { Code = "AUD", Symbol = "$", DecimalPlaces = 2, IsActive = true },
                    new() { Code = "USD", Symbol = "US$", DecimalPlaces = 2, IsActive = true }
                }),
                "/api/products/v1" => Page(new List<ProductDto>
                {
                    new()
                    {
                        Id = CreditProductId, Code = "CREDIT", Name = "Credits", UnitTypeCode = "POINT", UnitTypeName = "Point", IsActive = true,
                        Variants =
                        [
                            new()
                            {
                                Id = CreditStandardId, Code = "STANDARD", Name = "Standard", IsDefault = true, IsActive = true,
                                CurrentPrices =
                                [
                                    new() { CurrencyCode = "AUD", CurrencyIsActive = true, Amount = 1.50m },
                                    new() { CurrencyCode = "USD", CurrencyIsActive = true, Amount = 1.00m }
                                ]
                            }
                        ]
                    }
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

        private static HttpResponseMessage Paginated<T>(params T[] items) => Page(items);
    }
}
