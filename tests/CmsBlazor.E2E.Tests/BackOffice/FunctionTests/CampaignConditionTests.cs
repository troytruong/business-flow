using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using Xunit;

namespace CmsBlazor.E2E.Tests.BackOffice.FunctionTests;

// The condition catalogue (what a rule may test, and how values are normalised), the evaluator
// (whether conditions hold for an event's facts), the matcher (which campaigns an event fires) and the
// trigger registry. All pure -- no database, no fixture -- so every field and operator is covered
// here, in-process. CampaignEngineTests covers how they're used.
public sealed class CampaignConditionTests
{
    private static readonly CampaignTriggerDefinition Registered = ConsumerRegisteredTrigger.TriggerDefinition;

    [Fact]
    public void Values_are_validated_and_normalised_against_the_catalogue()
    {
        Assert.Null(Normalize(CampaignConditionField.ConsumerRole, CampaignConditionOperator.IsAnyOf, ["ndisprovider", "NDISProvider", "NDISSupportCoordinator"], out var roles));
        Assert.Equal(["NDISProvider", "NDISSupportCoordinator"], roles);

        Assert.Null(Normalize(CampaignConditionField.EmailDomain, CampaignConditionOperator.Is, [" @Example.ORG "], out var domains));
        Assert.Equal(["example.org"], domains);

        Assert.Null(Normalize(CampaignConditionField.OccurredAt, CampaignConditionOperator.Before, ["2026-10-01T09:30"], out var dates));
        Assert.Equal(new DateTime(2026, 10, 1, 9, 30, 0, DateTimeKind.Utc), DateTime.Parse(dates[0]).ToUniversalTime());

        // Unknown values, operators a field doesn't take, and the wrong number of values are refused.
        Assert.NotNull(Normalize(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["Admin"], out _));
        Assert.NotNull(Normalize(CampaignConditionField.EmailDomain, CampaignConditionOperator.Before, ["example.org"], out _));
        Assert.NotNull(Normalize(CampaignConditionField.EmailDomain, CampaignConditionOperator.Is, ["not a domain"], out _));
        Assert.NotNull(Normalize(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["NDISProvider", "NDISParticipant"], out _));
        Assert.NotNull(Normalize(CampaignConditionField.ConsumerRole, CampaignConditionOperator.IsAnyOf, [], out _));
        Assert.NotNull(Normalize(CampaignConditionField.OccurredAt, CampaignConditionOperator.After, ["soon"], out _));

        // A field the trigger doesn't offer is refused, however valid its values.
        var rolesOnly = Registered with { Fields = [CampaignConditionField.ConsumerRole] };
        Assert.NotNull(CampaignConditionCatalogue.TryNormalize(rolesOnly, CampaignConditionField.EmailDomain, CampaignConditionOperator.Is, ["example.org"], out _));
        Assert.Null(CampaignConditionCatalogue.TryNormalize(rolesOnly, CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["NDISProvider"], out _));
    }

    [Fact]
    public void Text_conditions_compare_exactly_and_an_unknown_fact_matches_only_the_negative_operators()
    {
        var provider = new CampaignFacts().Set(CampaignConditionField.ConsumerRole, "NDISProvider").Set(CampaignConditionField.EmailDomain, "example.org");
        var unknown = new CampaignFacts();

        Assert.True(Holds(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["NDISProvider"], provider));
        Assert.False(Holds(CampaignConditionField.ConsumerRole, CampaignConditionOperator.IsNot, ["NDISProvider"], provider));
        Assert.True(Holds(CampaignConditionField.ConsumerRole, CampaignConditionOperator.IsAnyOf, ["NDISParticipant", "NDISProvider"], provider));
        Assert.False(Holds(CampaignConditionField.ConsumerRole, CampaignConditionOperator.IsNoneOf, ["NDISParticipant", "NDISProvider"], provider));
        Assert.True(Holds(CampaignConditionField.EmailDomain, CampaignConditionOperator.Is, ["example.org"], provider));
        Assert.False(Holds(CampaignConditionField.EmailDomain, CampaignConditionOperator.Is, ["example.com"], provider));

        Assert.False(Holds(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["NDISProvider"], unknown));
        Assert.True(Holds(CampaignConditionField.ConsumerRole, CampaignConditionOperator.IsNot, ["NDISProvider"], unknown));
        Assert.True(Holds(CampaignConditionField.EmailDomain, CampaignConditionOperator.IsNoneOf, ["example.org"], unknown));
    }

    [Fact]
    public void Before_and_after_split_every_moment_with_the_boundary_on_the_after_side()
    {
        var boundary = "2026-10-01T00:00:00.0000000Z";
        var justBefore = new CampaignFacts().Set(CampaignConditionField.OccurredAt, new DateTime(2026, 9, 30, 23, 59, 59, DateTimeKind.Utc));
        var exactly = new CampaignFacts().Set(CampaignConditionField.OccurredAt, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.True(Holds(CampaignConditionField.OccurredAt, CampaignConditionOperator.Before, [boundary], justBefore));
        Assert.False(Holds(CampaignConditionField.OccurredAt, CampaignConditionOperator.After, [boundary], justBefore));
        Assert.False(Holds(CampaignConditionField.OccurredAt, CampaignConditionOperator.Before, [boundary], exactly));
        Assert.True(Holds(CampaignConditionField.OccurredAt, CampaignConditionOperator.After, [boundary], exactly));
    }

    [Fact]
    public void A_rule_needs_all_its_conditions_and_one_with_none_matches_everything()
    {
        var facts = new CampaignFacts().Set(CampaignConditionField.ConsumerRole, "NDISProvider").Set(CampaignConditionField.EmailDomain, "example.org");
        CampaignCondition[] both =
        [
            new(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["NDISProvider"]),
            new(CampaignConditionField.EmailDomain, CampaignConditionOperator.Is, ["example.com"])
        ];

        Assert.False(CampaignConditionEvaluator.AllHold(both, facts));
        Assert.True(CampaignConditionEvaluator.AllHold(both[..1], facts));
        Assert.True(CampaignConditionEvaluator.AllHold([], facts));
    }

    [Fact]
    public void Facts_read_the_domain_off_an_email_and_survive_a_json_round_trip()
    {
        Assert.Equal("example.org", CampaignFacts.DomainOf("Casey@Example.ORG"));
        Assert.Null(CampaignFacts.DomainOf("no-at-sign"));

        var facts = new CampaignFacts()
            .Set(CampaignConditionField.ConsumerRole, "NDISParticipant")
            .Set(CampaignConditionField.EmailDomain, "example.org")
            .Set(CampaignConditionField.OccurredAt, new DateTime(2026, 10, 3, 1, 2, 3, DateTimeKind.Utc));
        var back = CampaignFacts.FromJson(facts.ToJson());
        Assert.Equal(facts.Values, back.Values);
        Assert.True(Holds(CampaignConditionField.OccurredAt, CampaignConditionOperator.After, ["2026-10-03T01:02:03Z"], back));

        // A snapshot written before facts were keyed by field still reads; a field it doesn't have isn't known.
        var old = CampaignFacts.FromJson("""{"consumerRole":"NDISProvider","emailDomain":"example.org","occurredAt":"2026-10-03T01:02:03.0000000Z"}""");
        Assert.Equal("NDISProvider", old[CampaignConditionField.ConsumerRole]);
        Assert.Equal("example.org", old[CampaignConditionField.EmailDomain]);
        Assert.Null(new CampaignFacts()[CampaignConditionField.ConsumerRole]);
    }

    [Fact]
    public void Matching_needs_the_campaign_active_at_that_moment_and_takes_its_first_holding_rule_by_priority()
    {
        var activated = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);
        Assert.Null(Normalize(CampaignConditionField.ConsumerRole, CampaignConditionOperator.Is, ["NDISProvider"], out var providerRole));
        var campaign = new CampaignEntity
        {
            StartsAt = activated.AddHours(-2),
            EndsAt = activated.AddDays(1),
            StatusHistories =
            [
                new() { Status = CampaignStatus.Draft, ChangedAt = activated.AddHours(-3) },
                new() { Status = CampaignStatus.Active, ChangedAt = activated },
                new() { Status = CampaignStatus.Paused, ChangedAt = activated.AddHours(2) }
            ],
            Rules =
            [
                // Listed out of order: priority decides, not position.
                new() { Name = "Everyone", TriggerType = CampaignTriggerType.ConsumerRegistered, Priority = 2 },
                new()
                {
                    Name = "Providers", TriggerType = CampaignTriggerType.ConsumerRegistered, Priority = 1,
                    Conditions = [new() { Field = CampaignConditionField.ConsumerRole, Operator = CampaignConditionOperator.Is, Value = CampaignConditionCatalogue.Serialize(providerRole) }]
                }
            ]
        };
        var provider = new CampaignFacts().Set(CampaignConditionField.ConsumerRole, "NDISProvider");
        var participant = new CampaignFacts().Set(CampaignConditionField.ConsumerRole, "NDISParticipant");

        string? Fired(DateTime at, CampaignFacts facts)
            => CampaignMatcher.Match(CampaignTriggerType.ConsumerRegistered, at, facts, [campaign]).SingleOrDefault()?.Rule.Name;

        Assert.Equal("Providers", Fired(activated.AddHours(1), provider));
        Assert.Equal("Everyone", Fired(activated.AddHours(1), participant));
        // Within its dates but not Active yet, and during the pause: nothing.
        Assert.Null(Fired(activated.AddHours(-1), provider));
        Assert.Null(Fired(activated.AddHours(3), provider));
    }

    [Fact]
    public void The_registry_finds_each_trigger_by_type_and_refuses_two_for_one_type()
    {
        var registry = new CampaignTriggerRegistry([new FakeTrigger(Registered)]);
        Assert.Same(Registered, registry.Find(CampaignTriggerType.ConsumerRegistered)!.Definition);
        Assert.Equal([Registered], registry.Definitions);

        // No implementation registered -> nothing a rule may react to.
        Assert.Null(new CampaignTriggerRegistry([]).Find(CampaignTriggerType.ConsumerRegistered));
        Assert.Throws<InvalidOperationException>(() => new CampaignTriggerRegistry([new FakeTrigger(Registered), new FakeTrigger(Registered)]));
    }

    private static string Normalize(CampaignConditionField field, CampaignConditionOperator op, string[] values, out List<string> normalized)
        => CampaignConditionCatalogue.TryNormalize(Registered, field, op, values, out normalized);

    private static bool Holds(CampaignConditionField field, CampaignConditionOperator op, string[] values, CampaignFacts facts)
    {
        Assert.Null(Normalize(field, op, values, out var normalized));
        return CampaignConditionEvaluator.Holds(new CampaignCondition(field, op, normalized), facts);
    }

    private sealed class FakeTrigger(CampaignTriggerDefinition definition) : ICampaignTrigger
    {
        public CampaignTriggerDefinition Definition => definition;

        public Task<(int Recorded, bool More)> DiscoverAsync(DateTime notBefore, CancellationToken cancellationToken)
            => Task.FromResult((0, false));

        public Task<IReadOnlyDictionary<Guid, CampaignFacts>> BuildFactsAsync(IReadOnlyList<CampaignTriggerEventEntity> events, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<Guid, CampaignFacts>>(new Dictionary<Guid, CampaignFacts>());

        public Task<IReadOnlyDictionary<Guid, string>> CheckPayoutsAsync(IReadOnlyList<PendingRewardPayout> payouts, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<Guid, string>>(new Dictionary<Guid, string>());
    }
}
