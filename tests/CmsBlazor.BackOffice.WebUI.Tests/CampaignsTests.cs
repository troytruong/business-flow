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

// The Campaigns page: the rule editor (built from the API's catalogue) saves a rule whole, a running
// campaign's rules are read-only, the low-budget warning shows, and a pending redemption can be
// cancelled.
public sealed class CampaignsTests : TestContext
{
    private static readonly Guid DraftId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid ActiveId = Guid.Parse("a0000000-0000-0000-0000-000000000002");
    private static readonly Guid PendingRedemptionId = Guid.Parse("a0000000-0000-0000-0000-000000000003");

    private readonly FakeCampaignsApi _api = new();

    public CampaignsTests()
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
    public async Task The_rule_editor_saves_a_rule_whole_with_its_conditions_and_reward_events()
    {
        var cut = await OpenAsync("SPRING-DRAFT");

        await cut.InvokeAsync(() => Button(cut, "+ Add rule").Click());
        cut.WaitForState(() => cut.FindAll(".rule-editor").Count == 1);
        await cut.InvokeAsync(() => Field(cut, "Rule name").Change("Providers"));
        await cut.InvokeAsync(() => Button(cut, "+ Condition").Click());
        // A new condition starts on the trigger's first field and that field's first operator.
        await cut.InvokeAsync(() => cut.Find(".condition-row select.condition-value").Change("NDISProvider"));
        await cut.InvokeAsync(() => Button(cut, "Save rule").Click());

        cut.WaitForState(() => cut.Markup.Contains("Rule saved."));
        var body = Assert.Single(_api.Requests, r => r.Method == HttpMethod.Post && r.Path == $"/api/campaigns/v1/{DraftId}/rules").Json;
        Assert.Equal("Providers", body.GetProperty("name").GetString());
        Assert.Equal("ConsumerRegistered", body.GetProperty("triggerType").GetString());
        Assert.Equal(1, body.GetProperty("priority").GetInt32());
        var condition = Assert.Single(body.GetProperty("conditions").EnumerateArray());
        Assert.Equal("ConsumerRole", condition.GetProperty("field").GetString());
        Assert.Equal("Is", condition.GetProperty("operator").GetString());
        Assert.Equal(["NDISProvider"], condition.GetProperty("values").EnumerateArray().Select(v => v.GetString()));
        var reward = Assert.Single(body.GetProperty("rewardEvents").EnumerateArray());
        Assert.Equal("Welcome credits", reward.GetProperty("name").GetString());
        Assert.Equal(200m, reward.GetProperty("points").GetDecimal());
        Assert.True(reward.GetProperty("oncePerConsumer").GetBoolean());

        // The saved rule shows on the campaign, described in words.
        Assert.Contains("Consumer role is NDISProvider", cut.Find(".campaign-rule").TextContent);
    }

    [Fact]
    public async Task A_running_campaigns_rules_are_read_only_its_low_budget_shows_and_a_pending_redemption_can_be_cancelled()
    {
        var cut = await OpenAsync("SPRING-LIVE");

        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent.Trim() is "+ Add rule" or "Edit");
        Assert.Contains("Rules are locked once a campaign has been activated", cut.Markup);
        Assert.Contains("can't cover the 50 pending credits", cut.Markup);
        Assert.Contains(cut.FindAll("button"), b => b.TextContent.Trim() == "Pause");

        cut.WaitForState(() => cut.FindAll("table.redemptions tbody tr").Count == 1);
        await cut.InvokeAsync(() => cut.Find("table.redemptions").QuerySelectorAll("button").First(b => b.TextContent.Trim() == "Cancel").Click());

        cut.WaitForState(() => cut.Markup.Contains("Cancelled Casey Consumer's Welcome credits."));
        Assert.Single(_api.Requests, r => r.Method == HttpMethod.Post && r.Path == $"/api/campaigns/v1/{ActiveId}/redemptions/{PendingRedemptionId}/cancel");
    }

    private async Task<IRenderedComponent<Campaigns>> OpenAsync(string code)
    {
        var cut = RenderComponent<Campaigns>();
        cut.WaitForState(() => cut.FindAll("tbody tr").Count == 2);
        var row = cut.FindAll("tbody tr").First(r => r.TextContent.Contains(code));
        await cut.InvokeAsync(() => row.QuerySelectorAll("button").First(b => b.TextContent.Trim() == "Manage").Click());
        cut.WaitForState(() => cut.Markup.Contains("Redemptions"));
        return cut;
    }

    private static AngleSharp.Dom.IElement Button(IRenderedFragment cut, string text)
        => cut.FindAll("button").First(b => b.TextContent.Trim() == text);

    private static AngleSharp.Dom.IElement Field(IRenderedFragment cut, string label)
        => cut.FindAll(".form-field").First(f => f.QuerySelector("label")?.TextContent.Trim() == label).QuerySelector("input, select")!;

    private sealed class FakeCampaignsApi : HttpMessageHandler
    {
        public List<RecordedRequest> Requests { get; } = [];

        private readonly CampaignDto _draft = new()
        {
            Id = DraftId, Code = "SPRING-DRAFT", Name = "Spring welcome", CurrencyCode = "AUD", FunderFullName = "Alex Admin",
            StartsAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), Status = "Draft"
        };

        private readonly CampaignDto _active = new()
        {
            Id = ActiveId, Code = "SPRING-LIVE", Name = "Spring live", CurrencyCode = "AUD", FunderFullName = "Alex Admin",
            StartsAt = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), Status = "Active", IssuedRedemptions = 1,
            Rules =
            [
                new()
                {
                    Id = Guid.NewGuid(), Name = "Everyone", TriggerType = "ConsumerRegistered", Priority = 1,
                    RewardEvents = [new() { Id = Guid.NewGuid(), Name = "Welcome credits", Points = 50m }]
                }
            ],
            Totals = new() { Pending = 1, PendingPoints = 50m, CreditPrice = 1m, PendingCost = 50m, FunderAvailable = 0m, LowBudget = true }
        };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(request.Method, path, body));

            if (request.Method == HttpMethod.Post && path == $"/api/campaigns/v1/{DraftId}/rules")
            {
                var json = Requests[^1].Json;
                var condition = json.GetProperty("conditions")[0];
                _draft.Rules.Add(new CampaignRuleDto
                {
                    Id = Guid.NewGuid(),
                    Name = json.GetProperty("name").GetString()!,
                    TriggerType = json.GetProperty("triggerType").GetString()!,
                    Priority = json.GetProperty("priority").GetInt32(),
                    Conditions =
                    [
                        new()
                        {
                            Field = condition.GetProperty("field").GetString()!,
                            Operator = condition.GetProperty("operator").GetString()!,
                            Values = condition.GetProperty("values").EnumerateArray().Select(v => v.GetString()!).ToList()
                        }
                    ]
                });
                return Json(_draft);
            }

            if (request.Method == HttpMethod.Post && path.EndsWith("/cancel"))
            {
                return Json(new RewardRedemptionDto { Id = PendingRedemptionId, Status = "Cancelled", ConsumerFullName = "Casey Consumer", RewardEventName = "Welcome credits" });
            }

            return path switch
            {
                "/api/campaigns/v1/catalogue" => Json(new CampaignCatalogueDto
                {
                    Triggers = [new() { Trigger = "ConsumerRegistered", Name = "A consumer registers", Fields = ["ConsumerRole", "EmailDomain", "OccurredAt"] }],
                    Fields =
                    [
                        new()
                        {
                            Field = "ConsumerRole", Name = "Consumer role", ValueKind = "Choice",
                            Operators = [new() { Operator = "Is", Name = "is" }, new() { Operator = "IsAnyOf", Name = "is any of", TakesManyValues = true }],
                            Options = ["NDISParticipant", "NDISProvider", "NDISSupportCoordinator"]
                        },
                        new() { Field = "EmailDomain", Name = "Email domain", ValueKind = "Domain", Operators = [new() { Operator = "Is", Name = "is" }] },
                        new() { Field = "OccurredAt", Name = "When it happened (UTC)", ValueKind = "DateTime", Operators = [new() { Operator = "Before", Name = "before" }] }
                    ]
                }),
                "/api/currencies/v1" => Page(new List<CurrencyDto> { new() { Code = "AUD", Name = "Australian Dollar", Symbol = "$", DecimalPlaces = 2, IsActive = true } }),
                "/api/campaigns/v1" => Page(new List<CampaignDto> { _draft, _active }),
                _ when path == $"/api/campaigns/v1/{ActiveId}" => Json(_active),
                _ when path == $"/api/campaigns/v1/{DraftId}/redemptions" => Json(new PaginatedData<RewardRedemptionDto>()),
                _ when path == $"/api/campaigns/v1/{ActiveId}/redemptions" => Json(new PaginatedData<RewardRedemptionDto>
                {
                    Items =
                    [
                        new()
                        {
                            Id = PendingRedemptionId, RuleName = "Everyone", RewardEventName = "Welcome credits", ConsumerFullName = "Casey Consumer",
                            ConsumerEmail = "casey@example.com", Points = 50m, Status = "Pending", IssuedAt = DateTime.UtcNow
                        }
                    ],
                    TotalCount = 1,
                    TotalFilteredCount = 1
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
