---
name: add-campaign-trigger
description: Implement a new CampaignTriggerType — something a consumer does that campaign rules can react to (e.g. the Phase 2 "estimation purchased" / "credit purchase completed") — as its own ICampaignTrigger — choosing recorded vs discovered, the enum members, new condition fields/operators/value kinds, the trigger class, its facts and payout checks, recording events in a handler's transaction, DI registration, and tests. Use when adding, changing or removing a campaign trigger or a condition field one offers.
---

A trigger is **one class** in `BusinessCommands/BackOffice/Campaigns/Triggers/` implementing
`ICampaignTrigger`. Everything that differs between trigger types lives there — which condition
fields it offers, how its events are found, what facts its conditions read, whether a redemption it
earned can still be paid. **`CampaignEngine`, `CampaignTriggerPipeline`, `CampaignMatcher`,
`RewardIssuer` (the limit, once-per-consumer), `RewardPayer` (the `Reward` transaction), the rule
editor and the API never change for a new trigger** —
if you find yourself adding `if (type == …)` to any of them, stop: it belongs in the trigger. Background (model, matching, payout, WELCOME): the `campaigns` skill.

```text
ICampaignTrigger                    Definition · DiscoverAsync · BuildFactsAsync · CheckPayoutsAsync
└─ CampaignTriggerBase              shared consumer facts (ConsumerRole, EmailDomain, OccurredAt) + AddFactsAsync hook;
   │                                shared payout check (account still exists) + AddPayoutChecksAsync hook; discovers nothing
   └─ DiscoveredCampaignTriggerBase cursor · 5-min overlap · batch 500 · records events · race catch → you write ReadSourcesAsync
CampaignTriggerRegistry             all registered triggers by type → engine, rule validation, GET /catalogue
```

## 0. Recorded or discovered?

| The action happens… | Kind | Base class | Events written by |
| --- | --- | --- | --- |
| in a handler that already writes `cms_blazor` (estimation purchase, transaction completed) | **recorded** | `CampaignTriggerBase` | the handler, **inside its own `ExecuteInTransactionAsync`** — atomic, no cursor, nothing missed |
| somewhere the CQRS hosts can't hook into — another database or host (accounts created by Identity.WebApi in `cms_consumer`) | **discovered** | `DiscoveredCampaignTriggerBase` | the engine, reading rows since the trigger's cursor |

Prefer **recorded** whenever possible. Discovery is for when there's no transaction to join.

## 1. Enum members (`Database.Cms/Enums`)

- Add the `CampaignTriggerType` member, with a comment saying what it is and who earns.
- If `SourceId` points into a table no trigger uses yet, add a `CampaignTriggerSourceType` member
  (`Transaction`, `Estimation`, …).
- Both are stored as strings — **no migration**. Never rename or remove a member once a rule or
  event uses it (stored rows stop loading). To retire a trigger, unregister its class instead:
  saving a rule on it is then refused, its pending events wait untouched, and rules on it never fire.

## 2. Condition fields

Reuse the shared ones first — `CampaignTriggerBase` fills `ConsumerRole`, `EmailDomain` and
`OccurredAt` for every trigger. For a fact only this trigger has:

1. **Field**: add a `CampaignConditionField` member and define it once in
   `CampaignConditionCatalogue.Fields` (display name, value kind, operators, options). A field is
   shared across every trigger that lists it, so name it for what it means, not for the trigger.
2. **Operator** (only if none fits, e.g. `AtLeast`/`AtMost` for numbers): add a
   `CampaignConditionOperator` member, its `OperatorName`, and decide `TakesManyValues`.
3. **Value kind** (only if Choice / Domain / DateTime don't fit, e.g. `Number`) — touch **all** of:
   - `CampaignConditionValueKind` member;
   - `CampaignConditionCatalogue.TryNormalize` — parse and canonicalise (invariant culture), plus its
     error message. Its default branch refuses every value;
   - `CampaignConditionEvaluator.Holds` — a compare method. Its default branch **never matches**, so
     a missing branch fails silently;
   - `CampaignFacts` — a `Set(field, <type>)` overload writing the same canonical text;
   - BackOffice `Campaigns.razor` — the value input in the condition row, `DescribeCondition`, and
     loading a saved rule into the form (each branches on `ValueKind`); bUnit-test it.

Catalogue `Options` are static. A field whose choices come from the database (e.g. active
currencies) needs the catalogue query to fill them per request — design that before building it.

## 3. The trigger class (`Triggers/<Name>Trigger.cs`)

`sealed`, a **static `TriggerDefinition`** (tests use it without DI),
`Definition => TriggerDefinition`, a cheap constructor (the registry builds every trigger on each rule save or
catalogue read — no I/O there).

**Recorded** — your own facts in `AddFactsAsync`:

```csharp
// "A consumer completes a credit purchase": recorded by UpdateTransactionStatusCommandHandler in the
// completing transaction; SourceId = the TransactionId.  (Illustrative — Phase 2, not built; the
// decimal PurchasePoints fact needs a Number value kind and its Set overload, see §2.)
public sealed class CreditPurchaseCompletedTrigger : CampaignTriggerBase
{
    public static CampaignTriggerDefinition TriggerDefinition { get; } = new(
        CampaignTriggerType.CreditPurchaseCompleted,
        "A consumer completes a credit purchase",
        [CampaignConditionField.ConsumerRole, CampaignConditionField.EmailDomain, CampaignConditionField.OccurredAt,
         CampaignConditionField.PurchasePoints]);

    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CreditPurchaseCompletedTrigger(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork)
        : base(consumerUnitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public override CampaignTriggerDefinition Definition => TriggerDefinition;

    protected override async Task AddFactsAsync(
        IReadOnlyList<CampaignTriggerEventEntity> events,
        IReadOnlyDictionary<Guid, CampaignFacts> facts,
        CancellationToken cancellationToken)
    {
        var sourceIds = events.Where(e => facts.ContainsKey(e.Id)).Select(e => e.SourceId).ToList();
        var points = await _unitOfWork.TransactionRepository.Query
            .AsNoTracking()
            .Where(t => sourceIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Quantity, cancellationToken);

        foreach (var triggerEvent in events)
        {
            if (facts.TryGetValue(triggerEvent.Id, out var eventFacts) && points.TryGetValue(triggerEvent.SourceId, out var quantity))
            {
                eventFacts.Set(CampaignConditionField.PurchasePoints, quantity);
            }
        }
    }
}
```

**Discovered** — only `ReadSourcesAsync`; copy `ConsumerRegisteredTrigger`. Its constructor takes
`ICmsUnitOfWork<BackOfficeIdentityEntity>`, the unit of work for the source's database, and
`ILogger<YourTrigger>`, passed to the base. The query must:

- filter `from <= OccurredAt <= to` (both inclusive) on a **UTC timestamp column set when the row is
  committed**, order ascending by that same column, and `Take(take)` — the last row's time becomes
  the cursor when the batch is full;
- project `new CampaignTriggerSource(sourceType, sourceId, consumerId, email, fullName, occurredAt)`;
- never yield the same `SourceId` for two different happenings (unique `(TriggerType, SourceId)`).

Rows committed more than 5 minutes after their timestamp are missed — if that can happen, it
should be a recorded trigger.

**Facts rules** (both kinds):

- **One batched query** for all `events`, never one per event. Fill only events present in
  `facts` — a missing one is a consumer whose account is gone, and it matches nothing.
- Read from **immutable source rows** keyed by `SourceId` (what happened then). The shared consumer
  facts are deliberately the account's **current** state; don't mix the two up for a new field.
- Read-only: no writes, no `SaveChangesAsync`, and **no `IIdentityContext.CurrentUser`** — this
  runs inside the recurring Hangfire job.
- A throw is safe — the engine logs it and leaves this trigger's events Pending, other triggers carry
  on — but it retries every minute, so don't throw for an expected case.

**Payout checks** (`AddPayoutChecksAsync`, optional) — just before paying, the engine hands each
trigger the Pending redemptions its events earned (`PendingRewardPayout`, with the event's
`SourceId`). Add `declines[payout.Id] = "<reason shown to admins>"` for any that must never be paid,
e.g. the purchase it rewards has since been refunded:

- A decline is **final** (the redemption is `Declined`, its slot goes back to the limit). Decline
  only what can never become payable again; anything temporary (budget, price) the engine already
  retries.
- Only `payouts` that passed the shared check arrive; one batched read, read-only, no
  `CurrentUser` — same rules as facts. A throw holds up only this trigger's payouts until next run.
- Never change *how* it's paid here: the `Reward` transaction is shared. A different kind of payout
  is a new `RewardType`, not a trigger.

## 4. Recording the event (recorded triggers only)

In the handler where the action happens, **inside the same `ExecuteInTransactionAsync`** that
does it, so the action and its event commit or roll back together. Put the write in **one** shared
repository function, `CampaignTriggerRecorder` in `DataExecutionQueries/Repositories/Extensions`, on
the trigger-event repository and generic over the identity type like `PartyLedgerExtensions` (never
the unit of work; the caller saves) — the first recorded trigger creates it:

```csharp
// consumerEmail already normalised by the caller (CampaignFacts.NormalizeEmail lives in BusinessCommands).
public static Task RecordCampaignTriggerAsync<TUserIdentity>(
    this ICampaignTriggerEventRepository<TUserIdentity> triggerEvents,
    CampaignTriggerType trigger, CampaignTriggerSourceType sourceType, Guid sourceId,
    Guid consumerId, string consumerEmail, string consumerFullName, DateTime occurredAt)
    where TUserIdentity : IdentityUser<Guid>
    => triggerEvents.AddAsync(new CampaignTriggerEventEntity
    {
        TriggerType = trigger, SourceType = sourceType, SourceId = sourceId,
        ConsumerId = consumerId,
        ConsumerEmail = consumerEmail,
        ConsumerFullName = consumerFullName ?? string.Empty,
        OccurredAt = occurredAt,
        Status = CampaignTriggerEventStatus.Pending
    });
```

- `ConsumerId` is **who earns** (paid to their credits); email and name are their snapshot.
- Record **every time** the action happens, whether or not a campaign is running. Matching uses
  status history at `OccurredAt`, so an event no campaign wants is simply evaluated with nothing
  issued.
- The trigger-event repository is on **both** hosts' `ICmsUnitOfWork`, so a PublicSite handler
  records too. The engine itself runs only in BackOffice, so **don't** register the trigger class in
  PublicSite.WebApi and don't enqueue anything: the recurring `CampaignProcessor` picks the event up
  within a minute.
- Never record from a `catch`, after the commit, or from a background job that might run twice.
  The unique index turns a duplicate into a `DbUpdateException` that rolls back the whole action.

## 5. Register it

One line in `AddCampaignEngine()` (`BusinessCommands/Extensions/CampaignServiceCollectionExtensions.cs`),
beside `ConsumerRegisteredTrigger`:

```csharp
services.AddScoped<ICampaignTrigger, YourTrigger>();
```

BackOffice `Program.cs` and `FunctionTestFixture` both call `AddCampaignEngine()`, so that's all the
wiring there is — don't register triggers anywhere else. The rule editor lists the new trigger and its fields from
`GET /api/campaigns/v1/catalogue`, and `SaveCampaignRuleRequest`'s `IValidatableObject` check (which
resolves `CampaignTriggerRegistry` from its `ValidationContext`) accepts rules on it. Two
registrations for one type throw when the registry is resolved.

## 6. Tests (in the same change)

- **`CampaignConditionTests`** (pure): `TryNormalize(YourTrigger.TriggerDefinition, …)` accepts the
  fields it offers and refuses one it doesn't; every new operator and value kind, normalised and
  evaluated, including the unknown-fact case.
- **`CampaignEngineTests`** (in-process, see `e2e-function-test`):
  - Arrange in a fresh `NewWindow()`, write the event directly (like `RecordRegistrationAsync`)
    plus its source row, run, then assert the facts snapshot
    (`CampaignFacts.FromJson(e.Facts)[YourField]`) and the redemption a condition on it earns or
    doesn't.
  - Discovered trigger: the cursor reads from the campaign's start, a row before it isn't recorded,
    re-running records nothing twice. Use `DateTime.UtcNow` and end the campaign in a `finally`.
  - Payout checks: issue a redemption with an **unfunded** funder (it stays Pending), make it
    unpayable (e.g. refund the source), fund the budget, run — assert `Declined`, the reason, no
    transaction, and `IssuedRedemptions` back down (see
    `A_redemption_whose_consumer_is_gone_by_payout_is_declined_and_gives_its_slot_back`).
- **E2E over HTTP** (`BackOffice/CampaignsControllerTests` + `CampaignScenario`):
  - Assert the catalogue lists the trigger with its fields.
  - Activate a campaign with a rule on it, perform the real action through its endpoint, then
    `ProcessAsync()` (the schedule is `never` under E2E).
  - Assert the redemption and the credits. For a recorded trigger, also assert that a **failed or
    cancelled** action earns nothing (its event rolled back with it).
- **bUnit** (`CampaignsTests`) when `Campaigns.razor` changed for a new value kind.

## 7. Docs and verify

- `campaigns` skill: add a row to its *Triggers* table and mention new fields. Plan doc
  (`docs/registration-campaigns-plan.md`): a dated revision note if it departs from Phase 2 there.
- `dotnet build CmsBlazor.slnx` → `dotnet format analyzers --diagnostics IDE0005 --verify-no-changes`
  → function tests, bUnit, then `up-cmsblazor` and the full E2E suite — **one after the other**,
  never overlapping (the E2E teardown removes images a running rebuild needs).

## Don't

- Don't branch on `CampaignTriggerType` outside the trigger class (engine, evaluator, handlers, UI).
- Don't write facts at recording time or add payload columns to `CampaignTriggerEvents` — facts are
  built at evaluation by the trigger and snapshotted then.
- Don't make discovery for something that happens in a `cms_blazor` handler — record it.
- Don't let `ReadSourcesAsync` order by one column and filter by another, or return local times.
- Don't add free-form conditions or per-trigger operators — operators belong to fields.
- Don't call `CurrentUser`, write, or call out to the network from `BuildFactsAsync`/`AddFactsAsync`/
  `AddPayoutChecksAsync`.
- Don't move money, price, or decide payout order in a trigger — paying is shared and oldest first
  across triggers.
