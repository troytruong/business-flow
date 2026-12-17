using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.DataExecutionQueries.Repositories.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Constants;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.E2E.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CmsBlazor.E2E.Tests.BackOffice.FunctionTests;

// The campaign engine, called directly against real Postgres: matching against status history, first
// match by priority, the limit, once-per-consumer, re-run safety, payout through Reward transactions,
// a short budget, a consumer gone before payout, registration discovery, and a failing trigger
// isolated from the run.
// CampaignsControllerTests covers the HTTP path.
//
// The engine processes EVERY pending event and redemption, so tests can't share a moment: each works
// in its own random window in the past, and a campaign only ever matches events inside its window.
[Collection("FunctionTest")]
public sealed class CampaignEngineTests
{
    private const string Aud = "AUD";
    private readonly FunctionTestFixture _fx;

    public CampaignEngineTests(FunctionTestFixture fixture) => _fx = fixture;

    [Fact]
    public async Task The_first_matching_rule_fires_and_each_reward_event_is_paid_by_its_own_reward_transaction()
    {
        var start = NewWindow();
        var funderId = await CreateFunderBudgetAsync(10_000m);
        var campaign = await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Providers", 1, [Condition(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, "NDISProvider")],
                [new("Welcome credits", 200m, true), new("Provider bonus", 100m, true)]),
            new RuleSpec("Everyone else", 2, [], [new("Welcome credits", 200m, true)]));

        var provider = await CreateConsumerAsync("NDISProvider", start.AddMinutes(5));
        var participant = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(6));
        var providerEvent = await RecordRegistrationAsync(provider, start.AddMinutes(5));
        var participantEvent = await RecordRegistrationAsync(participant, start.AddMinutes(6));

        await RunAsync();

        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        var providerRedemptions = await RedemptionsForAsync(uow, providerEvent);
        Assert.Equal(["Provider bonus", "Welcome credits"], providerRedemptions.Select(r => r.RewardEvent.Name).OrderBy(n => n));
        Assert.All(providerRedemptions, r => Assert.Equal(campaign.RuleIds["Providers"], r.RuleId));
        var participantRedemption = Assert.Single(await RedemptionsForAsync(uow, participantEvent));
        Assert.Equal(campaign.RuleIds["Everyone else"], participantRedemption.RuleId);

        // Every redemption paid by its own Completed Reward transaction, from the funder's AUD budget
        // to the consumer's credits, both ledger rows naming it.
        var price = await CreditPriceAsync(uow);
        foreach (var redemption in providerRedemptions.Append(participantRedemption))
        {
            Assert.Equal(RewardRedemptionStatus.Granted, redemption.Status);
            var transaction = await uow.TransactionRepository.Query.AsNoTracking()
                .Include(t => t.TransactionParty).Include(t => t.TransactionPayment)
                .SingleAsync(t => t.Id == redemption.TransactionId);
            Assert.Equal(TransactionType.Reward, transaction.TransactionType);
            Assert.Equal(TransactionStatus.Completed, transaction.Status);
            Assert.Equal(TransactionReferenceType.RewardRedemption, transaction.ReferenceEntityType);
            Assert.Equal(redemption.Id, transaction.ReferenceEntityId);
            Assert.Equal(Aud, transaction.CurrencyCode);
            Assert.Equal(redemption.Points, transaction.Quantity);
            Assert.Equal(redemption.Points * price, transaction.Amount);
            Assert.Equal(funderId, transaction.TransactionParty.FromPartyId);
            Assert.Equal(redemption.ConsumerId, transaction.TransactionParty.ToPartyId);
            Assert.Equal(PaymentType.Budget, transaction.TransactionPayment.PaymentType);

            Assert.True(await uow.BudgetHistoryRepository.Query.AnyAsync(h => h.TransactionId == transaction.Id
                && h.TransactionType == BudgetTransactionType.Outgoing && h.Amount == transaction.Amount));
            Assert.True(await uow.CreditHistoryRepository.Query.AnyAsync(h => h.TransactionId == transaction.Id
                && h.TransactionType == CreditTransactionType.Incoming && h.Amount == redemption.Points));
        }

        Assert.Equal(300m, await CreditsOfAsync(uow, provider.Id));
        Assert.Equal(200m, await CreditsOfAsync(uow, participant.Id));
        Assert.Equal(10_000m - 500m * price, await BudgetBalanceAsync(uow, funderId));
    }

    [Fact]
    public async Task Only_events_while_the_campaign_was_active_count_never_before_activation_or_during_a_pause()
    {
        var start = NewWindow();
        var funderId = await CreateFunderBudgetAsync(10_000m);
        // StartsAt two hours before activation, so the dates alone would let the early event in.
        var campaign = await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 50m, true)]));
        await AddStatusAsync(campaign.Id, CampaignStatus.Paused, start.AddMinutes(10));
        await AddStatusAsync(campaign.Id, CampaignStatus.Active, start.AddMinutes(20));

        var early = await RecordRegistrationAsync(await CreateConsumerAsync("NDISParticipant", start.AddMinutes(-30)), start.AddMinutes(-30));
        var paused = await RecordRegistrationAsync(await CreateConsumerAsync("NDISParticipant", start.AddMinutes(15)), start.AddMinutes(15));
        var resumed = await RecordRegistrationAsync(await CreateConsumerAsync("NDISParticipant", start.AddMinutes(25)), start.AddMinutes(25));

        await RunAsync();

        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        Assert.Empty(await RedemptionsForAsync(uow, early));
        Assert.Empty(await RedemptionsForAsync(uow, paused));
        Assert.Single(await RedemptionsForAsync(uow, resumed));
        // All three were evaluated, with their facts snapshotted.
        Assert.All(
            await uow.CampaignTriggerEventRepository.Query.AsNoTracking().Where(e => e.Id == early || e.Id == paused || e.Id == resumed).ToListAsync(),
            e =>
            {
                Assert.Equal(CampaignTriggerEventStatus.Evaluated, e.Status);
                Assert.Equal("NDISParticipant", CampaignFacts.FromJson(e.Facts)[CampaignConditionField.ConsumerRole]);
            });
    }

    [Fact]
    public async Task A_rule_firing_takes_all_its_redemptions_within_the_limit_or_none()
    {
        var start = NewWindow();
        var funderId = await CreateFunderBudgetAsync(10_000m);
        var campaign = await CreateCampaignAsync(funderId, start, maxRedemptions: 3,
            new RuleSpec("Two rewards", 1, [], [new("Welcome credits", 10m, true), new("Bonus", 5m, true)]));

        var first = await RecordRegistrationAsync(await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1)), start.AddMinutes(1));
        var second = await RecordRegistrationAsync(await CreateConsumerAsync("NDISParticipant", start.AddMinutes(2)), start.AddMinutes(2));

        await RunAsync();

        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        // 2 of the 3 slots used; the second firing needs 2 more and gets neither.
        Assert.All(await RedemptionsForAsync(uow, first), r => Assert.Equal(RewardRedemptionStatus.Granted, r.Status));
        var declined = await RedemptionsForAsync(uow, second);
        Assert.Equal(2, declined.Count);
        Assert.All(declined, r =>
        {
            Assert.Equal(RewardRedemptionStatus.Declined, r.Status);
            Assert.Null(r.TransactionId);
            Assert.Contains("limit", r.DeclineReason);
        });
        Assert.Equal(2, (await uow.CampaignRepository.Query.AsNoTracking().SingleAsync(c => c.Id == campaign.Id)).IssuedRedemptions);
    }

    [Fact]
    public async Task Once_per_consumer_holds_by_account_and_by_email_while_a_repeatable_reward_is_issued_every_time()
    {
        var start = NewWindow();
        var funderId = await CreateFunderBudgetAsync(10_000m);
        var campaign = await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 20m, true), new("Thanks", 1m, false)]));

        // The same email, registered again on a new account after the first was deleted.
        var email = $"ft-campaign-{Guid.NewGuid():N}@example.org";
        var original = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1), email);
        var again = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(2), email.ToUpperInvariant());
        var firstEvent = await RecordRegistrationAsync(original, start.AddMinutes(1));
        var secondEvent = await RecordRegistrationAsync(again, start.AddMinutes(2));

        await RunAsync();

        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        Assert.Equal(["Thanks", "Welcome credits"], (await RedemptionsForAsync(uow, firstEvent)).Select(r => r.RewardEvent.Name).OrderBy(n => n));
        // Only the repeatable reward again -- the welcome credits are once per email address.
        Assert.Equal(["Thanks"], (await RedemptionsForAsync(uow, secondEvent)).Select(r => r.RewardEvent.Name));
        Assert.Single(await uow.RewardRedemptionRepository.Query.AsNoTracking()
            .Where(r => r.RewardEventId == campaign.RewardEventIds["Welcome credits"]).ToListAsync());
    }

    [Fact]
    public async Task Running_again_issues_and_pays_nothing_twice()
    {
        var start = NewWindow();
        var funderId = await CreateFunderBudgetAsync(10_000m);
        await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 25m, true)]));
        var consumer = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1));
        var triggerEvent = await RecordRegistrationAsync(consumer, start.AddMinutes(1));

        await RunAsync();
        // Recording the same registration again is refused by the unique index -- one event per source.
        var duplicate = await Assert.ThrowsAnyAsync<Exception>(() => RecordRegistrationAsync(consumer, start.AddMinutes(1)));
        Assert.True(duplicate.Has<DbUpdateException>());
        await RunAsync();

        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        var redemption = Assert.Single(await RedemptionsForAsync(uow, triggerEvent));
        Assert.Equal(RewardRedemptionStatus.Granted, redemption.Status);
        Assert.Single(await uow.CreditHistoryRepository.Query.AsNoTracking().Where(h => h.TransactionId == redemption.TransactionId).ToListAsync());
        Assert.Equal(25m, await CreditsOfAsync(uow, consumer.Id));
    }

    [Fact]
    public async Task A_short_budget_leaves_the_redemption_pending_and_a_later_run_pays_it()
    {
        var start = NewWindow();
        // A funder whose budget doesn't hold AUD at all yet.
        var funderId = Guid.NewGuid();
        await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 40m, true)]));
        var consumer = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1));
        var triggerEvent = await RecordRegistrationAsync(consumer, start.AddMinutes(1));

        await RunAsync();
        using (var scope = _fx.CreateScope())
        {
            var uow = Cms(scope);
            var pending = Assert.Single(await RedemptionsForAsync(uow, triggerEvent));
            Assert.Equal(RewardRedemptionStatus.Pending, pending.Status);
            Assert.Null(pending.TransactionId);
            Assert.Equal(0m, await CreditsOfAsync(uow, consumer.Id));
        }

        await CreateFunderBudgetAsync(1_000m, funderId);
        await RunAsync();

        using (var scope = _fx.CreateScope())
        {
            var uow = Cms(scope);
            Assert.Equal(RewardRedemptionStatus.Granted, Assert.Single(await RedemptionsForAsync(uow, triggerEvent)).Status);
            Assert.Equal(40m, await CreditsOfAsync(uow, consumer.Id));
        }
    }

    // A trigger that can't find its events or build its facts is logged and skipped -- the run goes
    // on (here: payout), and its events wait, Pending, for a run where it works.
    [Fact]
    public async Task A_failing_trigger_leaves_its_events_pending_without_stopping_the_run()
    {
        var start = NewWindow();
        var funderId = await CreateFunderBudgetAsync(10_000m);
        await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 30m, true)]));
        var consumer = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1));
        var triggerEvent = await RecordRegistrationAsync(consumer, start.AddMinutes(1));

        using (var scope = _fx.CreateScope())
        {
            var failing = new CampaignTriggerRegistry([new FailingTrigger()]);
            var engine = ActivatorUtilities.CreateInstance<CampaignEngine>(scope.ServiceProvider, failing);
            var result = await engine.RunAsync(CancellationToken.None);
            Assert.Equal(0, result.EvaluatedEvents);
        }

        using (var scope = _fx.CreateScope())
        {
            var uow = Cms(scope);
            Assert.Equal(CampaignTriggerEventStatus.Pending,
                (await uow.CampaignTriggerEventRepository.Query.AsNoTracking().SingleAsync(e => e.Id == triggerEvent)).Status);
            Assert.Empty(await RedemptionsForAsync(uow, triggerEvent));
        }

        await RunAsync();

        using (var scope = _fx.CreateScope())
        {
            var uow = Cms(scope);
            Assert.Equal(RewardRedemptionStatus.Granted, Assert.Single(await RedemptionsForAsync(uow, triggerEvent)).Status);
            Assert.Equal(30m, await CreditsOfAsync(uow, consumer.Id));
        }
    }

    // Whether a redemption can still be paid is the trigger's call, made per trigger: one whose check
    // fails holds up only its own payouts, which wait, Pending, for a run where it works.
    [Fact]
    public async Task A_trigger_that_cant_check_its_payouts_leaves_them_pending()
    {
        var start = NewWindow();
        // Unfunded, so the first run issues the redemption but can't pay it.
        var funderId = Guid.NewGuid();
        await CreateCampaignAsync(funderId, start, maxRedemptions: null,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 35m, true)]));
        var consumer = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1));
        var triggerEvent = await RecordRegistrationAsync(consumer, start.AddMinutes(1));
        await RunAsync();
        await CreateFunderBudgetAsync(1_000m, funderId);

        using (var scope = _fx.CreateScope())
        {
            var failing = new CampaignTriggerRegistry([new FailingTrigger()]);
            var engine = ActivatorUtilities.CreateInstance<CampaignEngine>(scope.ServiceProvider, failing);
            Assert.Equal(0, (await engine.RunAsync(CancellationToken.None)).GrantedRedemptions);
        }

        using (var scope = _fx.CreateScope())
        {
            Assert.Equal(RewardRedemptionStatus.Pending, Assert.Single(await RedemptionsForAsync(Cms(scope), triggerEvent)).Status);
        }

        await RunAsync();

        using (var scope = _fx.CreateScope())
        {
            var uow = Cms(scope);
            Assert.Equal(RewardRedemptionStatus.Granted, Assert.Single(await RedemptionsForAsync(uow, triggerEvent)).Status);
            Assert.Equal(35m, await CreditsOfAsync(uow, consumer.Id));
        }
    }

    // CampaignTriggerBase's shared payout check: a redemption issued while the account existed but
    // deleted before it could be paid is declined -- never paid, and its slot goes back to the limit.
    [Fact]
    public async Task A_redemption_whose_consumer_is_gone_by_payout_is_declined_and_gives_its_slot_back()
    {
        var start = NewWindow();
        var funderId = Guid.NewGuid();
        var campaign = await CreateCampaignAsync(funderId, start, maxRedemptions: 5,
            new RuleSpec("Everyone", 1, [], [new("Welcome credits", 45m, true)]));
        var consumer = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(1));
        var triggerEvent = await RecordRegistrationAsync(consumer, start.AddMinutes(1));
        await RunAsync();

        using (var scope = _fx.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ConsumerIdentityDbContext>();
            await db.Users.Where(c => c.Id == consumer.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.IsDeleted, true));
        }

        await CreateFunderBudgetAsync(1_000m, funderId);
        await RunAsync();

        using (var scope = _fx.CreateScope())
        {
            var uow = Cms(scope);
            var redemption = Assert.Single(await RedemptionsForAsync(uow, triggerEvent));
            Assert.Equal(RewardRedemptionStatus.Declined, redemption.Status);
            Assert.Equal("The consumer's account no longer exists.", redemption.DeclineReason);
            Assert.Null(redemption.TransactionId);
            Assert.Equal(0, (await uow.CampaignRepository.Query.AsNoTracking().SingleAsync(c => c.Id == campaign.Id)).IssuedRedemptions);
            Assert.Equal(1_000m, await BudgetBalanceAsync(uow, funderId));
        }
    }

    // The only test that uses "now": discovery reads registrations up to the moment it runs. Its
    // campaign is ended in a finally, so no later test's events can match it.
    [Fact]
    public async Task Discovery_records_new_consumer_accounts_from_the_campaigns_start_and_the_run_rewards_them()
    {
        var start = DateTime.UtcNow.AddMinutes(-1);
        var funderId = await CreateFunderBudgetAsync(10_000m);
        var campaign = await CreateCampaignAsync(funderId, start, maxRedemptions: null, endsAt: start.AddHours(1),
            rules: new RuleSpec("Everyone", 1, [], [new("Welcome credits", 15m, true)]));

        try
        {
            // Every consumer is a PublicSite consumer, however the account was created. Discovery reads
            // from the earliest running campaign's start date (two hours before its activation here):
            // an account from before that date isn't even recorded, and one between the start date
            // and the activation is recorded but earns nothing -- the campaign wasn't Active yet.
            var newAccount = await CreateConsumerAsync("NDISParticipant", DateTime.UtcNow);
            var beforeStart = await CreateConsumerAsync("NDISParticipant", start.AddHours(-3));
            var beforeActivation = await CreateConsumerAsync("NDISParticipant", start.AddMinutes(-10));

            CampaignRunResult result;
            using (var scope = _fx.CreateScope())
            {
                result = await scope.ServiceProvider.GetRequiredService<CampaignEngine>().RunAsync(CancellationToken.None);
            }

            Assert.True(result.DiscoveredEvents >= 1);
            using var assertScope = _fx.CreateScope();
            var uow = Cms(assertScope);
            Assert.True(await uow.CampaignTriggerEventRepository.Query.AnyAsync(e => e.SourceId == newAccount.Id));
            Assert.Equal(15m, await CreditsOfAsync(uow, newAccount.Id));
            Assert.False(await uow.CampaignTriggerEventRepository.Query.AnyAsync(e => e.SourceId == beforeStart.Id));
            Assert.True(await uow.CampaignTriggerEventRepository.Query.AnyAsync(e => e.SourceId == beforeActivation.Id));
            Assert.Equal(0m, await CreditsOfAsync(uow, beforeActivation.Id));
        }
        finally
        {
            await AddStatusAsync(campaign.Id, CampaignStatus.Ended, DateTime.UtcNow);
        }
    }

    // ── Arrange helpers ────────────────────────────────────────────────────

    private sealed record ConsumerRef(Guid Id, string Email);

    private sealed record RewardSpec(string Name, decimal Points, bool OncePerConsumer);

    private sealed record RuleSpec(string Name, int Priority, CampaignRuleConditionEntity[] Conditions, RewardSpec[] RewardEvents);

    private sealed record CampaignRef(Guid Id, Dictionary<string, Guid> RuleIds, Dictionary<string, Guid> RewardEventIds);

    // The registration trigger, broken: whatever it's asked, it throws.
    private sealed class FailingTrigger : ICampaignTrigger
    {
        public CampaignTriggerDefinition Definition => ConsumerRegisteredTrigger.TriggerDefinition;

        public Task<(int Recorded, bool More)> DiscoverAsync(DateTime notBefore, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Discovery is down.");

        public Task<IReadOnlyDictionary<Guid, CampaignFacts>> BuildFactsAsync(IReadOnlyList<CampaignTriggerEventEntity> events, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Facts are down.");

        public Task<IReadOnlyDictionary<Guid, string>> CheckPayoutsAsync(IReadOnlyList<PendingRewardPayout> payouts, CancellationToken cancellationToken)
            => throw new InvalidOperationException("Payout checks are down.");
    }

    // A random hour in the past, far from every other test's.
    private static DateTime NewWindow()
        => DateTime.UtcNow.Date.AddDays(-Random.Shared.Next(30, 20_000)).AddHours(Random.Shared.Next(0, 24));

    private static CampaignRuleConditionEntity Condition(CampaignConditionField field, CampaignConditionOperator op, params string[] values)
    {
        Assert.Null(CampaignConditionCatalogue.TryNormalize(ConsumerRegisteredTrigger.TriggerDefinition, field, op, values, out var normalized));
        return new CampaignRuleConditionEntity { Field = field, Operator = op, Value = CampaignConditionCatalogue.Serialize(normalized) };
    }

    private static ICmsUnitOfWork<BackOfficeIdentityEntity> Cms(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();

    // An Active campaign that started at `start` (Draft an hour before, dated two hours before), with
    // its rules, conditions and reward events.
    private Task<CampaignRef> CreateCampaignAsync(Guid funderId, DateTime start, int? maxRedemptions, params RuleSpec[] rules)
        => CreateCampaignAsync(funderId, start, maxRedemptions, start.AddHours(2), rules);

    private async Task<CampaignRef> CreateCampaignAsync(Guid funderId, DateTime start, int? maxRedemptions, DateTime endsAt, params RuleSpec[] rules)
    {
        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        var campaign = new CampaignEntity
        {
            Code = $"FT-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            Name = "Function test campaign",
            CurrencyCode = Aud,
            FunderId = funderId,
            FunderType = PartyType.BackOfficeUser,
            FunderFullName = "Function Test Funder",
            StartsAt = start.AddHours(-2),
            EndsAt = endsAt,
            MaxRedemptions = maxRedemptions,
            Status = CampaignStatus.Active
        };
        await uow.CampaignRepository.AddAsync(campaign);
        await uow.CampaignStatusHistoryRepository.AddAsync(new CampaignStatusHistoryEntity { CampaignId = campaign.Id, Status = CampaignStatus.Draft, ChangedAt = start.AddHours(-1) });
        await uow.CampaignStatusHistoryRepository.AddAsync(new CampaignStatusHistoryEntity { CampaignId = campaign.Id, Status = CampaignStatus.Active, ChangedAt = start });

        var ruleIds = new Dictionary<string, Guid>();
        foreach (var rule in rules)
        {
            var added = new CampaignRuleEntity { CampaignId = campaign.Id, Name = rule.Name, TriggerType = CampaignTriggerType.ConsumerRegistered, Priority = rule.Priority };
            await uow.CampaignRuleRepository.AddWithChildrenAsync(added, rule.Conditions,
                rule.RewardEvents.Select(e => new CampaignRewardEventEntity { Name = e.Name, RewardType = RewardType.GrantCredits, Points = e.Points, OncePerConsumer = e.OncePerConsumer }));
            ruleIds[rule.Name] = added.Id;
        }

        await uow.SaveChangesAsync();
        // By name -- the first rule's, where two rules share one.
        var rewardEvents = await uow.CampaignRewardEventRepository.Query.AsNoTracking()
            .Where(e => e.Rule.CampaignId == campaign.Id)
            .OrderBy(e => e.Rule.Priority)
            .Select(e => new { e.Name, e.Id })
            .ToListAsync();
        var rewardEventIds = rewardEvents.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First().Id);
        return new CampaignRef(campaign.Id, ruleIds, rewardEventIds);
    }

    private async Task AddStatusAsync(Guid campaignId, CampaignStatus status, DateTime at)
    {
        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        await uow.CampaignRepository.Query.Where(c => c.Id == campaignId).ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, status));
        await uow.CampaignStatusHistoryRepository.AddAsync(new CampaignStatusHistoryEntity { CampaignId = campaignId, Status = status, ChangedAt = at });
        await uow.SaveChangesAsync();
    }

    // A funder's AUD budget with `balance` available (a new funder unless one is given).
    private async Task<Guid> CreateFunderBudgetAsync(decimal balance, Guid? funderId = null)
    {
        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        var id = funderId ?? Guid.NewGuid();
        await uow.BudgetRepository.AddAsync(new BudgetEntity { OwnerId = id, OwnerType = PartyType.BackOfficeUser, CurrencyCode = Aud, Balance = balance });
        await uow.SaveChangesAsync();
        return id;
    }

    private async Task<ConsumerRef> CreateConsumerAsync(string role, DateTime createdDate, string? email = null)
    {
        using var scope = _fx.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConsumerIdentityDbContext>();
        email ??= $"ft-campaign-{Guid.NewGuid():N}@example.org";
        var consumer = new ConsumerIdentityEntity
        {
            Id = Guid.NewGuid(),
            UserName = $"{Guid.NewGuid():N}@example.org",
            NormalizedUserName = $"{Guid.NewGuid():N}",
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = $"FT {role}",
            ClientId = $"FT-{Guid.NewGuid():N}"[..24],
            CreatedDate = createdDate,
            SecurityStamp = Guid.NewGuid().ToString()
        };
        consumer.Roles.Add(await db.Roles.SingleAsync(r => r.Name == role));
        db.Users.Add(consumer);
        await db.SaveChangesAsync();
        return new ConsumerRef(consumer.Id, email);
    }

    // What discovery records for a new consumer account, written directly so the test controls the moment.
    private async Task<Guid> RecordRegistrationAsync(ConsumerRef consumer, DateTime occurredAt)
    {
        using var scope = _fx.CreateScope();
        var uow = Cms(scope);
        var triggerEvent = new CampaignTriggerEventEntity
        {
            TriggerType = CampaignTriggerType.ConsumerRegistered,
            SourceType = CampaignTriggerSourceType.Consumer,
            SourceId = consumer.Id,
            ConsumerId = consumer.Id,
            ConsumerEmail = CampaignFacts.NormalizeEmail(consumer.Email),
            ConsumerFullName = "FT consumer",
            OccurredAt = occurredAt,
            Status = CampaignTriggerEventStatus.Pending
        };
        await uow.CampaignTriggerEventRepository.AddAsync(triggerEvent);
        await uow.SaveChangesAsync();
        return triggerEvent.Id;
    }

    private async Task RunAsync()
    {
        using var scope = _fx.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CampaignEngine>().RunAsync(CancellationToken.None);
    }

    // ── Assert helpers ─────────────────────────────────────────────────────

    private static Task<List<RewardRedemptionEntity>> RedemptionsForAsync(ICmsUnitOfWork<BackOfficeIdentityEntity> uow, Guid triggerEventId)
        => uow.RewardRedemptionRepository.Query.AsNoTracking()
            .Include(r => r.RewardEvent)
            .Where(r => r.TriggerEventId == triggerEventId)
            .ToListAsync();

    private static async Task<decimal> CreditsOfAsync(ICmsUnitOfWork<BackOfficeIdentityEntity> uow, Guid consumerId)
        => await uow.CreditRepository.Query.AsNoTracking()
            .Where(c => c.OwnerId == consumerId && c.OwnerType == PartyType.Consumer)
            .Select(c => (decimal?)c.Balance)
            .FirstOrDefaultAsync() ?? 0m;

    private static Task<decimal> BudgetBalanceAsync(ICmsUnitOfWork<BackOfficeIdentityEntity> uow, Guid funderId)
        => uow.BudgetRepository.Query.AsNoTracking()
            .Where(b => b.OwnerId == funderId && b.CurrencyCode == Aud)
            .Select(b => b.Balance)
            .SingleAsync();

    private static async Task<decimal> CreditPriceAsync(ICmsUnitOfWork<BackOfficeIdentityEntity> uow)
        => (await uow.VariantPriceRepository.FindSellableAsync(ProductCodes.Credit, null, Aud, CancellationToken.None))!.UnitPrice;
}
