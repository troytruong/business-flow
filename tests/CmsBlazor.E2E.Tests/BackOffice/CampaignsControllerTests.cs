using System.Net;
using CmsBlazor.E2E.Tests.Infrastructure;
using Xunit;
using static CmsBlazor.E2E.Tests.BackOffice.CampaignScenario;

namespace CmsBlazor.E2E.Tests.BackOffice;

// Campaigns over HTTP: every endpoint of CampaignsController, the lock once a campaign runs, the
// funder-only moves, and the engine end to end -- new consumers (registered through the OTP flow, or
// created by an admin -- every consumer is a PublicSite consumer) earning a tiered reward paid from the
// funder's budget. CampaignEngineTests covers the engine's edge cases
// in-process (pauses, limits, once-per-email, re-runs).
[Collection("E2E")]
public sealed class CampaignsControllerTests
{
    private readonly E2EFixture _fx;
    private readonly CampaignScenario _campaigns;

    public CampaignsControllerTests(E2EFixture fixture)
    {
        _fx = fixture;
        _campaigns = new CampaignScenario(fixture);
    }

    [Fact]
    public async Task Campaign_round_trip_covers_every_endpoint_and_locks_its_rules_once_it_runs()
    {
        // What a rule can react to and test.
        using var catalogueResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/campaigns/v1/catalogue");
        Assert.Equal(HttpStatusCode.OK, catalogueResponse.StatusCode);
        var catalogue = await ReadDataAsync<CampaignCatalogueDto>(catalogueResponse);
        Assert.Contains("ConsumerRole", Assert.Single(catalogue.Triggers, t => t.Trigger == "ConsumerRegistered").Fields);
        Assert.Contains("NDISProvider", Assert.Single(catalogue.Fields, f => f.Field == "ConsumerRole").Options);

        var (funderId, funderToken) = await _campaigns.CreateFundedAdminAsync(0m);

        // A campaign pays from a budget -- never in credits -- and must end after it starts.
        using var creditsResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, "/api/campaigns/v1", new
        {
            code = $"e2e-{Guid.NewGuid():N}"[..20], name = "In credits", currencyCode = "CREDIT", startsAt = DateTime.UtcNow
        });
        Assert.Equal(HttpStatusCode.BadRequest, creditsResponse.StatusCode);
        // A validation handler's refusal: keyed by its error code, its message also the title.
        var creditsProblem = await ApiProblem.ReadAsync(creditsResponse);
        Assert.StartsWith("CREDIT isn't an active real currency", creditsProblem.Title);
        Assert.Equal(creditsProblem.Title, Assert.Single(creditsProblem.Errors["ValidationFailed"]));
        using var backwardsResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, "/api/campaigns/v1", new
        {
            code = $"e2e-{Guid.NewGuid():N}"[..20], name = "Backwards", currencyCode = "AUD", startsAt = DateTime.UtcNow, endsAt = DateTime.UtcNow.AddDays(-1)
        });
        Assert.Equal(HttpStatusCode.BadRequest, backwardsResponse.StatusCode);
        Assert.Equal(["The campaign must end after it starts."], (await ApiProblem.ReadAsync(backwardsResponse)).Errors["EndsAt"]);

        // A malformed request never reaches a handler: its annotations answer with a standard
        // ValidationProblemDetails, every failing field under its own key.
        using var malformedResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, "/api/campaigns/v1", new
        {
            code = "", name = " ", currencyCode = "", startsAt = DateTime.UtcNow
        });
        Assert.Equal(HttpStatusCode.BadRequest, malformedResponse.StatusCode);
        var malformed = await ApiProblem.ReadAsync(malformedResponse);
        Assert.Equal(400, malformed.Status);
        Assert.Equal("One or more validation errors occurred.", malformed.Title);
        Assert.NotNull(malformed.TraceId);
        Assert.Equal(["Code is required."], malformed.Errors["Code"]);
        Assert.Equal(["Name is required."], malformed.Errors["Name"]);
        Assert.Equal(["Choose the currency the campaign pays in."], malformed.Errors["CurrencyCode"]);

        var campaign = await _campaigns.CreateCampaignAsync(funderToken, maxRedemptions: 50);
        try
        {
            Assert.Equal("Draft", campaign.Status);
            Assert.Equal(funderId, campaign.FunderId);
            Assert.Empty(campaign.Rules);

            using var duplicateResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, "/api/campaigns/v1", new
            {
                code = campaign.Code, name = "Again", currencyCode = "AUD", startsAt = DateTime.UtcNow
            });
            Assert.Equal(HttpStatusCode.BadRequest, duplicateResponse.StatusCode);

            using var updateDraftResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Put, $"/api/campaigns/v1/{campaign.Id}", new
            {
                name = "E2E Campaign Renamed", description = "Edited.", currencyCode = "AUD", startsAt = campaign.StartsAt, endsAt = campaign.EndsAt, maxRedemptions = 40
            });
            Assert.Equal(HttpStatusCode.OK, updateDraftResponse.StatusCode);
            Assert.Equal(40, (await ReadDataAsync<CampaignDto>(updateDraftResponse)).MaxRedemptions);

            using var noRulesResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/activate", new { });
            Assert.Equal(HttpStatusCode.BadRequest, noRulesResponse.StatusCode);

            // A rule is checked against the catalogue: unknown values, an operator its field doesn't
            // take, no reward event, or a fraction of a credit are refused.
            foreach (var invalid in new[]
            {
                Rule("Bad role", 1, [Condition("ConsumerRole", "Is", "Admin")], Reward("Credits", 10m)),
                Rule("Bad operator", 1, [Condition("EmailDomain", "Before", "example.org")], Reward("Credits", 10m)),
                Rule("No reward", 1, []),
                Rule("Fraction", 1, [], Reward("Credits", 1.5m))
            })
            {
                using var invalidResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/rules", invalid);
                Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
            }

            // Saved whole, values normalised.
            campaign = await _campaigns.AddRuleAsync(funderToken, campaign.Id,
                Rule("Providers", 1, [Condition("ConsumerRole", "IsAnyOf", "ndisprovider")], Reward("Welcome credits", 200m), Reward("Provider bonus", 100m)));
            var providers = Assert.Single(campaign.Rules);
            Assert.Equal(["NDISProvider"], Assert.Single(providers.Conditions).Values);
            Assert.Equal(2, providers.RewardEvents.Count);

            using var samePriorityResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/rules",
                Rule("Everyone", 1, [], Reward("Welcome credits", 200m)));
            Assert.Equal(HttpStatusCode.BadRequest, samePriorityResponse.StatusCode);
            campaign = await _campaigns.AddRuleAsync(funderToken, campaign.Id, Rule("Everyone", 2, [], Reward("Welcome credits", 200m)));
            var everyone = Assert.Single(campaign.Rules, r => r.Name == "Everyone");

            using var updateRuleResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Put, $"/api/campaigns/v1/{campaign.Id}/rules/{everyone.Id}",
                Rule("Everyone else", 3, [], Reward("Welcome credits", 150m)));
            Assert.Equal(HttpStatusCode.OK, updateRuleResponse.StatusCode);
            var updated = Assert.Single((await ReadDataAsync<CampaignDto>(updateRuleResponse)).Rules, r => r.Id == everyone.Id);
            Assert.Equal(("Everyone else", 3, 150m), (updated.Name, updated.Priority, Assert.Single(updated.RewardEvents).Points));

            using var deleteRuleResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Delete, $"/api/campaigns/v1/{campaign.Id}/rules/{everyone.Id}");
            Assert.Equal(HttpStatusCode.OK, deleteRuleResponse.StatusCode);
            Assert.Single((await ReadDataAsync<CampaignDto>(deleteRuleResponse)).Rules);

            // Activating commits the funder's budget, so it's theirs alone.
            using var notFunderResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/activate", new { });
            Assert.Equal(HttpStatusCode.Forbidden, notFunderResponse.StatusCode);
            Assert.Equal("Active", (await _campaigns.ChangeStatusAsync(funderToken, campaign.Id, "activate")).Status);

            // Locked once it runs: rules, currency and start; the name, end and limit can still change.
            using var lockedRuleResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/rules",
                Rule("Late", 5, [], Reward("Credits", 10m)));
            Assert.Equal(HttpStatusCode.BadRequest, lockedRuleResponse.StatusCode);
            using var lockedDeleteResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Delete, $"/api/campaigns/v1/{campaign.Id}/rules/{providers.Id}");
            Assert.Equal(HttpStatusCode.BadRequest, lockedDeleteResponse.StatusCode);
            using var lockedCurrencyResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Put, $"/api/campaigns/v1/{campaign.Id}", new
            {
                name = "E2E Campaign", currencyCode = "USD", startsAt = campaign.StartsAt, endsAt = campaign.EndsAt, maxRedemptions = 40
            });
            Assert.Equal(HttpStatusCode.BadRequest, lockedCurrencyResponse.StatusCode);
            using var runningUpdateResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Put, $"/api/campaigns/v1/{campaign.Id}", new
            {
                name = "E2E Campaign Live", currencyCode = "AUD", startsAt = campaign.StartsAt, endsAt = DateTime.UtcNow.AddHours(2), maxRedemptions = 30
            });
            Assert.Equal(HttpStatusCode.OK, runningUpdateResponse.StatusCode);
            Assert.Equal("E2E Campaign Live", (await ReadDataAsync<CampaignDto>(runningUpdateResponse)).Name);

            // Any admin may pause; only the funder resumes.
            Assert.Equal("Paused", (await _campaigns.ChangeStatusAsync(_fx.AdminAccessToken, campaign.Id, "pause")).Status);
            using var notFunderResumeResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/resume", new { });
            Assert.Equal(HttpStatusCode.Forbidden, notFunderResumeResponse.StatusCode);
            Assert.Equal("Active", (await _campaigns.ChangeStatusAsync(funderToken, campaign.Id, "resume")).Status);

            using var listResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/campaigns/v1?pageSize=500");
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            Assert.Contains((await PaginatedData<CampaignDto>.ReadAsync(listResponse)).Items, c => c.Id == campaign.Id);
            using var searchResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1?searchTerm={campaign.Code}");
            var search = await PaginatedData<CampaignDto>.ReadAsync(searchResponse);
            Assert.Equal(campaign.Id, Assert.Single(search.Items).Id);
            Assert.True(search.TotalCount > search.TotalFilteredCount);
            using var redemptionsResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1/{campaign.Id}/redemptions?status=Pending");
            Assert.Equal(HttpStatusCode.OK, redemptionsResponse.StatusCode);
            Assert.Empty((await ReadDataAsync<PaginatedDto<RewardRedemptionDto>>(redemptionsResponse)).Items);

            // A running campaign can't be deleted, but it can be cloned into a Draft that can.
            using var deleteActiveResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Delete, $"/api/campaigns/v1/{campaign.Id}");
            Assert.Equal(HttpStatusCode.BadRequest, deleteActiveResponse.StatusCode);
            using var cloneResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/clone",
                new { code = $"e2e-{Guid.NewGuid():N}"[..20] });
            Assert.Equal(HttpStatusCode.OK, cloneResponse.StatusCode);
            var clone = await ReadDataAsync<CampaignDto>(cloneResponse);
            Assert.Equal("Draft", clone.Status);
            Assert.NotEqual(funderId, clone.FunderId);
            Assert.Equal(["Providers"], clone.Rules.Select(r => r.Name));
            using var deleteCloneResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Delete, $"/api/campaigns/v1/{clone.Id}");
            Assert.Equal(HttpStatusCode.OK, deleteCloneResponse.StatusCode);
            using var deletedResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1/{clone.Id}");
            Assert.Equal(HttpStatusCode.NotFound, deletedResponse.StatusCode);

            // Ended is final.
            Assert.Equal("Ended", (await _campaigns.ChangeStatusAsync(_fx.AdminAccessToken, campaign.Id, "end")).Status);
            using var endedUpdateResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Put, $"/api/campaigns/v1/{campaign.Id}", new
            {
                name = "Too late", currencyCode = "AUD", startsAt = campaign.StartsAt
            });
            Assert.Equal(HttpStatusCode.BadRequest, endedUpdateResponse.StatusCode);
            using var endedResumeResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/resume", new { });
            Assert.Equal(HttpStatusCode.BadRequest, endedResumeResponse.StatusCode);

            var unknown = Guid.NewGuid();
            using var unknownResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1/{unknown}");
            Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);
            Assert.Equal(["Campaign not found."], (await ApiProblem.ReadAsync(unknownResponse)).Errors["NotFound"]);
            using var unknownRedemptionsResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/campaigns/v1/{unknown}/redemptions");
            Assert.Equal(HttpStatusCode.NotFound, unknownRedemptionsResponse.StatusCode);
            using var unknownCancelResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/redemptions/{unknown}/cancel", new { });
            Assert.Equal(HttpStatusCode.NotFound, unknownCancelResponse.StatusCode);

            // Admins only.
            var (_, editorToken) = await _fx.CreateAndLoginBackOfficeUserAsync("Editor");
            using var editorResponse = await _campaigns.SendAsync(editorToken, HttpMethod.Get, "/api/campaigns/v1?pageSize=500");
            Assert.Equal(HttpStatusCode.Forbidden, editorResponse.StatusCode);
            var forbidden = await ApiProblem.ReadAsync(editorResponse);
            Assert.Equal(403, forbidden.Status);
            Assert.Contains("Forbidden", forbidden.Errors.Keys);
            using var anonymousResponse = await _fx.BackOfficeApi.GetAsync("/api/campaigns/v1?pageSize=500");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        }
        finally
        {
            await _campaigns.EndQuietlyAsync(campaign.Id);
        }
    }

    [Fact]
    public async Task New_consumers_earn_the_tiered_reward_from_the_funders_budget_and_earlier_ones_dont()
    {
        var (funderId, funderToken) = await _campaigns.CreateFundedAdminAsync(1_000m);
        var price = await _campaigns.CreditPriceAsync();
        var campaign = await _campaigns.CreateCampaignAsync(funderToken);
        try
        {
            await _campaigns.AddRuleAsync(funderToken, campaign.Id,
                Rule("Providers", 1, [Condition("ConsumerRole", "Is", "NDISProvider")], Reward("Welcome credits", 200m), Reward("Provider bonus", 100m)));
            await _campaigns.AddRuleAsync(funderToken, campaign.Id, Rule("Everyone else", 2, [], Reward("Welcome credits", 200m)));

            // Registered before the campaign was activated: never eligible.
            var (early, _, _) = await _fx.RegisterAndLoginConsumerAsync();
            await _campaigns.ChangeStatusAsync(funderToken, campaign.Id, "activate");

            var (provider, _, _) = await _fx.RegisterAndLoginConsumerAsync(role: "NDISProvider");
            var (participant, _, _) = await _fx.RegisterAndLoginConsumerAsync();
            // An account an admin creates is a new consumer too.
            var adminCreated = await CreateConsumerAsAdminAsync();

            var run = await _campaigns.ProcessAsync();
            Assert.True(run.GrantedRedemptions >= 4);

            var redemptions = await _campaigns.GetRedemptionsAsync(campaign.Id);
            Assert.Equal(["Provider bonus", "Welcome credits"], redemptions.Where(r => r.ConsumerId == provider).Select(r => r.RewardEventName).OrderBy(n => n));
            Assert.All(redemptions.Where(r => r.ConsumerId == provider), r => Assert.Equal("Providers", r.RuleName));
            Assert.Equal("Everyone else", Assert.Single(redemptions, r => r.ConsumerId == participant).RuleName);
            Assert.Equal("Everyone else", Assert.Single(redemptions, r => r.ConsumerId == adminCreated).RuleName);
            Assert.DoesNotContain(redemptions, r => r.ConsumerId == early);
            Assert.All(redemptions, r => Assert.Equal("Granted", r.Status));

            Assert.Equal(300m, await CreditsOfAsync(provider));
            Assert.Equal(200m, await CreditsOfAsync(participant));
            Assert.Equal(200m, await CreditsOfAsync(adminCreated));
            Assert.Equal(0m, await CreditsOfAsync(early));

            // Each redemption is its own Completed Reward transaction, paid from the funder's budget.
            using var transactionsResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/transactions/v1?partyId={provider}&pageSize=500");
            var rewards = ((await PaginatedData<TransactionDto>.ReadAsync(transactionsResponse)).Items).Where(t => t.TransactionType == "Reward").ToList();
            Assert.Equal(2, rewards.Count);
            Assert.All(rewards, t =>
            {
                Assert.Equal("Completed", t.Status);
                Assert.Equal("RewardRedemption", t.ReferenceEntityType);
                Assert.Equal("Budget", t.PaymentType);
                Assert.Equal(funderId, t.FromPartyId);
                Assert.Equal("AUD", t.CurrencyCode);
                Assert.Equal(t.Quantity * price, t.Amount);
            });

            using var budgetResponse = await _campaigns.SendAsync(funderToken, HttpMethod.Get, "/api/budgets/v1/mine");
            var aud = Assert.Single((await ReadDataAsync<BudgetDto>(budgetResponse)).Balances, b => b.CurrencyCode == "AUD");
            Assert.Equal(1_000m - 700m * price, aud.Balance);

            var totals = (await _campaigns.GetCampaignAsync(campaign.Id)).Totals;
            Assert.Equal((4, 700m, 700m * price), (totals.Granted, totals.GrantedPoints, totals.AmountSpent));

            // Running again changes nothing.
            await _campaigns.ProcessAsync();
            Assert.Equal(redemptions.Count, (await _campaigns.GetRedemptionsAsync(campaign.Id)).Count);
            Assert.Equal(300m, await CreditsOfAsync(provider));
        }
        finally
        {
            await _campaigns.EndQuietlyAsync(campaign.Id);
        }
    }

    [Fact]
    public async Task A_redemption_waits_while_the_funders_budget_is_short_and_can_be_cancelled()
    {
        // A funder whose budget holds AUD but has nothing in it.
        var (_, funderToken) = await _campaigns.CreateFundedAdminAsync(0m);
        var campaign = await _campaigns.CreateCampaignAsync(funderToken);
        try
        {
            await _campaigns.AddRuleAsync(funderToken, campaign.Id, Rule("Everyone", 1, [], Reward("Welcome credits", 50m)));
            await _campaigns.ChangeStatusAsync(funderToken, campaign.Id, "activate");
            var (consumer, _, _) = await _fx.RegisterAndLoginConsumerAsync();

            await _campaigns.ProcessAsync();

            var pending = Assert.Single(await _campaigns.GetRedemptionsAsync(campaign.Id), r => r.ConsumerId == consumer);
            Assert.Equal("Pending", pending.Status);
            Assert.Null(pending.TransactionId);
            var waiting = await _campaigns.GetCampaignAsync(campaign.Id);
            Assert.True(waiting.Totals.LowBudget);
            Assert.Equal(1, waiting.IssuedRedemptions);

            using var cancelResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/redemptions/{pending.Id}/cancel", new { });
            Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
            Assert.Equal("Cancelled", (await ReadDataAsync<RewardRedemptionDto>(cancelResponse)).Status);
            using var cancelAgainResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, $"/api/campaigns/v1/{campaign.Id}/redemptions/{pending.Id}/cancel", new { });
            Assert.Equal(HttpStatusCode.BadRequest, cancelAgainResponse.StatusCode);

            // Its slot is given back, and nothing was paid.
            var cancelled = await _campaigns.GetCampaignAsync(campaign.Id);
            Assert.Equal((0, 1, false), (cancelled.IssuedRedemptions, cancelled.Totals.Cancelled, cancelled.Totals.LowBudget));
            Assert.Equal(0m, await CreditsOfAsync(consumer));
        }
        finally
        {
            await _campaigns.EndQuietlyAsync(campaign.Id);
        }
    }

    // The seeded WELCOME campaign: every new consumer gets 200 credits once, paid from the seeded
    // admin's AUD budget. The fixture keeps it paused; this fact resumes it and pauses it again.
    [Fact]
    public async Task The_seeded_welcome_campaign_gives_every_new_consumer_200_credits_once()
    {
        var welcome = await _campaigns.GetCampaignAsync(_fx.WelcomeCampaignId);
        Assert.Equal("WELCOME", welcome.Code);
        Assert.Equal("AUD", welcome.CurrencyCode);
        var rule = Assert.Single(welcome.Rules);
        Assert.Equal("ConsumerRegistered", rule.TriggerType);
        Assert.Empty(rule.Conditions);
        var reward = Assert.Single(rule.RewardEvents);
        Assert.Equal((200m, true), (reward.Points, reward.OncePerConsumer));

        using var adminBudgetResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, "/api/budgets/v1/mine");
        var adminId = (await ReadDataAsync<BudgetDto>(adminBudgetResponse)).OwnerId;
        Assert.Equal(adminId, welcome.FunderId);

        await _fx.ResumeWelcomeCampaignAsync();
        try
        {
            var (consumer, _, _) = await _fx.RegisterAndLoginConsumerAsync();
            await _campaigns.ProcessAsync();

            Assert.Equal(200m, await CreditsOfAsync(consumer));
            Assert.Equal("Granted", Assert.Single(await _campaigns.GetRedemptionsAsync(welcome.Id), r => r.ConsumerId == consumer).Status);
            using var transactionsResponse = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/transactions/v1?partyId={consumer}&pageSize=500");
            var payout = Assert.Single((await PaginatedData<TransactionDto>.ReadAsync(transactionsResponse)).Items, t => t.TransactionType == "Reward");
            Assert.Equal(adminId, payout.FromPartyId);

            // First time only.
            await _campaigns.ProcessAsync();
            Assert.Equal(200m, await CreditsOfAsync(consumer));
        }
        finally
        {
            await _fx.PauseWelcomeCampaignAsync();
        }
    }

    private async Task<decimal> CreditsOfAsync(Guid consumerId)
    {
        using var response = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Get, $"/api/consumers/v1/{consumerId}/credits");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadDataAsync<ConsumerCreditDto>(response)).Balance;
    }

    private async Task<Guid> CreateConsumerAsAdminAsync()
    {
        var email = $"e2e-campaign-admin-made-{Guid.NewGuid():N}@example.com";
        using var response = await _campaigns.SendAsync(_fx.AdminAccessToken, HttpMethod.Post, "/api/consumers/v1", new
        {
            email, userName = email, fullName = "E2E Admin-made Consumer", password = "E2ePassw0rd!"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadDataAsync<ConsumerDto>(response)).Id;
    }
}
