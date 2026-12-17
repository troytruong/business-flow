---
name: campaigns
description: Work on campaign management — campaigns with rules, conditions and reward events that reward consumers for what they do (registering on the PublicSite, for now); the per-trigger ICampaignTrigger implementations and their registry; the condition catalogue and evaluator; the CampaignEngine (discover → evaluate → pay out) and its recurring CampaignProcessor job; reward redemptions paid by Reward transactions from the funder's budget; the BackOffice CampaignsController and Campaigns page; the PublicSite "my rewards" endpoint and dashboard note. Use when changing any of these, adding a trigger or condition field, or touching how rewards are issued or paid.
---

A **campaign** has **rules**; a rule reacts to one **trigger** and has **conditions** (all must
hold) and **reward events**. The design and its 12 decisions are in
[docs/registration-campaigns-plan.md](../../../docs/registration-campaigns-plan.md); Phase 1 (registration
trigger) is built, Phase 2 (estimation / credit-purchase triggers) and the anonymous register-page
banner are not.

## Model (`Database.Cms`, all in `cms_blazor`)

| Table | What it is |
| --- | --- |
| `Campaigns` | Code (unique, upper-cased), currency (a real one), funder `(FunderId, FunderType = BackOfficeUser)` + name snapshot, `StartsAt`/`EndsAt`, `MaxRedemptions` (null = none), `IssuedRedemptions` counter, `Status` (Draft/Active/Paused/Ended) |
| `CampaignStatusHistories` | append-only: every status a campaign entered, `ChangedAt` |
| `CampaignRules` | `TriggerType`, `Priority` (unique per campaign) |
| `CampaignRuleConditions` | `Field`, `Operator`, `Value` (a normalised JSON array of strings) |
| `CampaignRewardEvents` | `RewardType` (`GrantCredits`), whole `Points`, `OncePerConsumer` |
| `CampaignTriggerEvents` | something a consumer did, shared by every campaign; unique `(TriggerType, SourceId)`; `Facts` (jsonb) snapshotted at evaluation; `Pending → Evaluated` |
| `CampaignTriggerCursors` | per discovered trigger: `DiscoveredUntil` |
| `RewardRedemptions` | one consumer earning one reward event once; `Pending/Granted/Declined/Cancelled`; `TransactionId` set exactly when Granted (CHECK) |

A "registration" is any new consumer account (`ConsumerIdentityEntity.CreatedDate` in
`cms_consumer`): every consumer is a PublicSite consumer, whether they registered themselves or an
admin created the account, so there is no registration-source column and discovery doesn't
distinguish them.

## Rules that hold it together

- **Each trigger is isolated in its own `ICampaignTrigger`** (see *Triggers* below); the engine,
  matching, the limit and payout never branch on `CampaignTriggerType`.
- **Conditions come only from the trigger's definition + `CampaignConditionCatalogue`**
  (`BackOffice/Campaigns/Engine`) — never free-form expressions. The trigger says which fields it
  offers; the catalogue defines each field once (value kind, operators) and normalises values
  (canonical role names, lower-case domains, round-trip UTC dates). Rule save validates against both
  in `SaveCampaignRuleRequest`'s `IValidatableObject` (400; a trigger with no registered
  implementation is refused) — the Draft/priority checks are its `Validations/Commands/` handlers — the evaluator compares by the
  field's value kind, and `GET /api/campaigns/v1/catalogue` serves both to the rule editor.
- **Facts** (`CampaignFacts`) are a bag of text values keyed by `CampaignConditionField`, snapshotted
  as JSON on the event when evaluated. An event whose consumer's account is gone gets no facts and
  matches nothing.
- `CampaignConditionEvaluator` is pure — conditions AND together; a rule with none matches every
  event of its trigger. "before" is strict, "at or after" is inclusive.
- **Matching** (`CampaignMatcher`, pure): a campaign matches an event only if its **status
  history** says it was **Active at the event's `OccurredAt`** and the event is within
  `StartsAt`/`EndsAt` — never `Status`, so nothing during a pause or before activation counts,
  however late it's evaluated. Per campaign, the **first rule by priority** whose conditions hold
  fires. Campaigns are independent — their rewards stack.
- **Each reward event issues exactly one redemption per triggering event** (unique
  `(RewardEventId, TriggerEventId)`); once-per-consumer events also fill `OncePerConsumerId`/
  `OncePerConsumerEmail` (each unique with `RewardEventId`; NULLs don't collide), so re-registering
  with the same email earns nothing.
- **The limit is all-or-nothing per firing**: `IssuedRedemptions + n <= MaxRedemptions` in one
  conditional `ExecuteUpdate`; otherwise the firing's redemptions are recorded `Declined`. Cancelling
  a Pending redemption gives its slot back.
- **Before paying, the redemption's trigger says whether it still can be** (`CheckPayoutsAsync`, per
  trigger): `CampaignTriggerBase` declines one whose consumer's account is gone, a trigger adds its own
  reasons in `AddPayoutChecksAsync`. A decline is final and gives the slot back to the limit.
- **Payout = a `Reward` transaction** — the same for every trigger, oldest first across all of them —
  created `Completed`, from the funder (`PaymentType.Budget`)
  to the consumer, snapshotting the `CREDIT` product's default variant priced in the campaign's
  currency (`FindSellableAsync`), `ReferenceEntityType = RewardRedemption`. In one transaction:
  the transaction rows, the redemption's `Pending → Granted` claim, `TryDebitAsync` on the funder's
  budget (available only), `CreditAsync` on the consumer — budgets before credits. A short budget or
  a missing price throws `PayoutAbortedException`, rolls back, and is retried next run.
- **No locks**: every race is a conditional update or a unique index (event claim, limit counter,
  once-per-consumer, payout claim), so *Process now* is safe beside the schedule.
- **Exceptions come wrapped** by the units of work (`SaveChangesAsync` → `Exception`,
  `ExecuteInTransactionAsync` → `RepositoryException`) — catch with
  `catch (Exception ex) when (ex.Has<DbUpdateException>())` (`BusinessCommands/Extensions/ExceptionExtensions`).
- **Lifecycle** (`ChangeCampaignStatusCommandHandler`): activate/resume are **funder-only** (403
  otherwise); activate needs ≥1 rule, each with a reward event, a future end, the Credit product
  priced in the currency, and the funder's budget holding it. Pause/end: any admin. Rules,
  currency, funder and start are locked once Active — **clone** to change them. Delete: Drafts only
  (hard delete, cascades). The engine closes campaigns whose `EndsAt` passed (history row at
  `EndsAt`); an Ended campaign still pays what it promised, a Paused one pays nothing until resumed.

## Triggers (`BackOffice/Campaigns/Triggers`)

| Type | Role |
| --- | --- |
| `ICampaignTrigger` | the contract: `Definition` (type, name, offered fields), `DiscoverAsync`, `BuildFactsAsync`, `CheckPayoutsAsync` |
| `CampaignTriggerBase` | shared consumer facts (`ConsumerRole`, `EmailDomain`, `OccurredAt`) from the current account, and the shared payout check (account still exists); `AddFactsAsync` / `AddPayoutChecksAsync` hooks for the trigger's own; discovers nothing |
| `DiscoveredCampaignTriggerBase` | cursor, 5-minute overlap, batch of 500, recording events, moving the cursor, the race catch; a trigger implements only `ReadSourcesAsync` |
| `CampaignTriggerRegistry` | every registered trigger by type (two for one type throws at resolve) — engine, validation and the catalogue query all go through it |
| `ConsumerRegisteredTrigger` | new consumer accounts by `CreatedDate`; `TriggerDefinition` is static so tests can use it |

The engine runs each trigger's discovery, evaluation and payout checks **separately**, each in a
try/catch: a trigger that fails is logged, its events or payouts stay Pending, and the others carry
on. Paying itself is shared and runs oldest first across triggers, so none jumps the queue for a
funder's budget.

**Adding, changing or retiring a trigger** — and any condition field, operator or value kind one
offers — follows the **`add-campaign-trigger`** skill. The engine doesn't change.

## The seeded WELCOME campaign

`SeedWelcomeCampaign` (`Core/Sql/Campaigns/create_welcome_campaign.sql`) seeds code `WELCOME`,
**Active from when the migration runs**: one rule reacting to every registration (no conditions),
one once-per-consumer reward event — **200 credits for every new consumer, first time only** —
funded by the bootstrap admin's AUD budget (fixed id `dd7b7c75-…`). It's an ordinary campaign: not
retroactive, and admins can pause, end or clone it. Its Down refuses once it has issued redemptions.
The PublicSite dashboard says the credits are on their way, then nudges toward a first estimate.

Both test fixtures **pause it** before anything registers (E2E over HTTP —
`E2EFixture.WelcomeCampaignId`/`PauseWelcomeCampaignAsync`/`ResumeWelcomeCampaignAsync`; the
function fixture directly), so no other test's consumer earns it. The fact about it resumes it and
pauses it again in a `finally`.

## Running it (`BackOffice/Campaigns/Engine`)

| Class | Does | Per trigger? |
| --- | --- | --- |
| `CampaignEngine` | orchestrates only: `CloseEndedCampaignsAsync` → each trigger's pipeline → pay | — |
| `CampaignTriggerPipeline` | for ONE trigger: discover (only while an Active campaign reacts to it, from the earliest one's start) → evaluate its Pending events in batches of 100 → check its Pending payouts; each stage in its own try/catch | **the only place** |
| `CampaignMatcher` | pure: which campaigns an event fires, by which rule | no |
| `RewardIssuer` | one transaction per event: claim it, once-per-consumer, the limit, the redemptions | no |
| `RewardPayer` | pays cleared payouts **oldest first across triggers** (one `Reward` transaction each), or declines one | no |
| `QueryExtensions/CampaignEngineQueryExtensions` | the engine's query shapes — `EndedBy`, `ActiveReactingTo`, `PendingOf`, `MatchableFor`, `PendingPayoutsOf`, `ToPendingRewardPayouts` (`IQueryable` → `IQueryable`; executed by the engine and pipeline) | — |

All registered by `services.AddCampaignEngine()` (shared `BusinessCommands/Extensions/CampaignServiceCollectionExtensions`),
which BackOffice `Program.cs` and `FunctionTestFixture` both call — triggers are registered there
and only there. A failing stage of one trigger is logged; the next stage and the other triggers
still run; paying and closing are shared, so their failures fail the run.

- `CampaignProcessor` (`[Queue("default")]`, `[DisableConcurrentExecution]`) is the codebase's
  first **recurring** job, scheduled by `app.UseCampaignProcessorSchedule()` (BackOffice
  `Extensions/HangFireExtensions.cs`) as `campaign-processor` on
  `Campaigns:ProcessorCron` (every minute by default; `never` removes it — the E2E fixture does).
- `POST /api/campaigns/v1/process` runs the same thing inline and returns a `CampaignRunResult`.

## API

- BackOffice `api/campaigns/v1` (class-level Admin): `GET catalogue`, list/get/create/update/delete,
  `POST/PUT/DELETE {id}/rules[/{ruleId}]` (a rule saved whole), `POST {id}/activate|pause|resume|end|clone`,
  `GET {id}/redemptions` (paginated; `status`, `ruleId`), `POST {id}/redemptions/{rid}/cancel`,
  `POST process`.
- PublicSite `api/campaigns/v1/mine` (`[CmsPublicSiteAuthorize]`): the caller's Pending/Granted
  rewards. A register-page offer would need an anonymous action — **not approved**; don't add one
  without explicit instruction.

## UI and tests

- BackOffice *Campaigns* page (`Campaigns.razor`): list, create, detail with lifecycle, totals and
  the low-budget warning, the catalogue-driven rule editor, redemptions with *Cancel*. PublicSite
  dashboard shows "…are on their way" while a reward is Pending.
- Tests: `BackOffice/FunctionTests/CampaignConditionTests` (pure: catalogue, evaluator, facts,
  matcher, registry), `CampaignEngineTests` (in-process, including a failing trigger built with
  `ActivatorUtilities` and its own registry; each test works in its own past time window because
  the engine processes everything pending),
  `BackOffice/CampaignsControllerTests` + `CampaignScenario` (own funded admin, campaigns ended in a
  `finally`), `PublicSite/CampaignsControllerTests`, bUnit `CampaignsTests`.
