# Plan: campaign management — rules, conditions and reward events

Status: **Phase 1 implemented** (build steps 1–10) with decisions 1–11 as recommended — see the
`campaigns` skill for the live rules. **Not built:** Phase 2 (decision 6: the *estimation purchased*
and *credit purchase completed* triggers and their condition fields) and the register-page banner
(decision 12 needs explicit approval for an anonymous endpoint). This replaces the earlier
single-reward registration design: a registration bonus is now one campaign with one rule.

> **Revised (user decision, 2026-10-03): no registration source.** Every consumer is a PublicSite
> consumer, whether they registered themselves or an admin created the account, so the planned
> `RegistrationSource` column was dropped before it shipped (fact 3 and the column below no longer
> apply): any new consumer account counts as a registration, and admin-created consumers are
> eligible too. Where this plan says otherwise, the `campaigns` skill wins.

> **Added (user decision, 2026-10-03): the standing WELCOME campaign.** Every consumer who registers
> gets 200 credits the first time, to encourage creating estimations. It's seeded Active by the
> `SeedWelcomeCampaign` migration, funded by the bootstrap admin's AUD budget, and is otherwise an
> ordinary campaign admins can pause, end or clone.

> **Added (user request, 2026-10-03): one implementation per trigger.** Everything that differs
> between `CampaignTriggerType`s lives in that trigger's `ICampaignTrigger`
> (`BackOffice/Campaigns/Triggers`): its definition (name and the condition fields it offers), how
> its events are found, the facts its conditions read, and whether a redemption it earned can still
> be paid (checked per trigger before payout; the shared check is that the consumer's account still
> exists). `CampaignTriggerRegistry` finds them by type; the engine, matching, limits and moving
> the money (a `Reward` transaction, oldest first across triggers) don't change per trigger. `CampaignConditionCatalogue`
> keeps only the shared field definitions. Discovered triggers (registration) derive
> `DiscoveredCampaignTriggerBase`; Phase 2's recorded triggers will derive `CampaignTriggerBase`.
> One trigger failing is logged and doesn't stop the others. The engine itself only orchestrates:
> per-trigger work is `CampaignTriggerPipeline`, matching `CampaignMatcher` (pure), issuing
> `RewardIssuer`, paying `RewardPayer`, all wired by `AddCampaignEngine()`. See the `campaigns` skill.

## What you asked for

- A **campaign** has many **rules**.
- A **rule** has many **conditions** and many **reward events** (the "effective events").
- When **any one** of a campaign's rules has its conditions met, that rule's reward events fire.
- **Each reward event issues exactly one reward redemption** to the consumer: a record that the
  consumer earned that reward, which is then paid out.

The first thing a rule reacts to is a consumer **registering on the PublicSite**, as before. The
model is general, so a rule can later react to other things a consumer does, such as buying an
estimation or buying credits.

### How the wording maps onto the design

| Your term | Here | Example |
| --- | --- | --- |
| Campaign | `Campaigns` row: dates, status, who pays, the currency it pays in, an optional limit | "Spring welcome" |
| Rule | `CampaignRules` row: **what it reacts to** (its trigger), a priority, its conditions and reward events | "NDIS providers" |
| Condition | `CampaignRuleConditions` row: *field*, *operator*, *value* | consumer role **is** NDISProvider |
| Effective (reward) event | `CampaignRewardEvents` row: what the consumer gets | "Welcome credits: 200" |
| Reward redemption | `RewardRedemptions` row: one consumer earning one reward event once, then paid out by one transaction | Casey earned "Welcome credits" |

### Worked example

"Spring welcome" runs from 1 to 31 October, paid in AUD from Alex's budget:

| Priority | Rule | Reacts to | Conditions (all must hold) | Reward events |
| --- | --- | --- | --- | --- |
| 1 | NDIS providers | Registration | consumer role **is** NDISProvider | "Welcome credits" 200 · "Provider bonus" 100 |
| 2 | Everyone else | Registration | *(none: matches every registration)* | "Welcome credits" 200 |

- A provider registers on 5 October. Rule 1 matches first, so its two reward events fire. That's
  two redemptions and two `Reward` transactions: 200 and 100 credits, each paid from Alex's AUD
  budget.
- A participant registers. Rule 1 fails, rule 2 matches, and they get one redemption of 200
  credits.
- The same provider can't earn "Welcome credits" twice, even by deleting the account and
  registering again with the same email.

## What the codebase already decides for us

1. **Credits only move through a transaction, and are only ever bought with money.** Every
   `CreditHistories` row needs a `TransactionId`, and there's no manual adjustment. So a redemption
   is paid out by a real transaction: **from the campaign's funder to the consumer**, out of the
   funder's **budget** in the campaign's currency, at the Credit product's price in that currency.
   It works like an admin's credit sale, created directly as `Completed`. The redemption is
   campaign bookkeeping that points at that transaction; it isn't a second money record.
2. **Registration can't grant anything itself.** It happens in Identity.WebApi, which only reaches
   `cms_consumer`. The money is in `cms_blazor`, and no database transaction spans both. So
   registrations are **discovered afterwards**, by a BackOffice job that can read `cms_consumer`
   and write `cms_blazor`.
3. **Nothing records how a consumer came to exist.** Self-registered and admin-created consumers
   look alike, so a `RegistrationSource` column is needed.
4. **Things a consumer does in `cms_blazor`** (buying an estimation, completing a credit purchase)
   **can be recorded atomically** in the same transaction as the purchase. They need no discovery.
5. **There is no recurring Hangfire job yet.** `IHangFireService` can trigger or remove one, but
   nothing registers one. This would be the first. The BackOffice host works the `default` queue.
6. **New anonymous endpoints need your explicit approval** (CLAUDE.md). A register-page banner is
   read before anyone signs in, and partner auth isn't wired into PublicSite.WebApi. So that banner
   is decision 12.

## Decisions for you to confirm

| # | Decision | Recommendation |
| --- | --- | --- |
| 1 | **How a rule's conditions combine** | **All of them must hold (AND).** Alternatives are separate rules, which gives OR across rules, as you described. A rule with no conditions matches everything it reacts to, which is useful as a catch-all last rule. |
| 2 | **Two rules of one campaign match the same event** | **The first by priority wins.** Only its reward events fire. This makes tiers ("providers 300, everyone else 200") safe and predictable. The alternative, every matching rule firing, stacks rewards and is easy to overpay by mistake. |
| 3 | **"One reward event issues one redemption"** | **One redemption per reward event per triggering event.** Each reward event is also **once per consumer** by default: one redemption per consumer *and* per email address, so re-registering earns nothing. It can be switched to *every time* for repeatable rewards (Phase 2 purchase bonuses). The database enforces both. |
| 4 | **How a redemption reaches the consumer** | **Automatically.** It's paid out in the background, within about a minute. The alternative, the consumer clicking *Claim*, adds expiry and unclaimed-reward handling for little gain now. |
| 5 | **Several campaigns match the same event** | **Campaigns are independent, and their rewards stack.** Each campaign pays from its own funder and applies its own rules and limit. Exclusivity between campaigns can come later if needed. |
| 6 | **What a rule can react to, and what to build first** | **Phase 1: registration only**, with the engine and the condition catalogue built general. **Phase 2: *estimation purchased* and *credit purchase completed***, which are atomic records written by the existing handlers. Their condition fields are listed below. |
| 7 | **Changing an Active campaign** | **Rules, conditions, reward events, currency, funder and start date are locked once Active**, because consumers qualify on that promise. Name, description, end date and limit can still change. To change the rules, **clone** it into a new Draft and end the old one. A Draft can be edited freely or deleted. |
| 8 | **Who pays, and when** | Unchanged from the earlier design. **The admin who creates the campaign is its funder.** The funder pays **per redemption**, out of *available* budget in the campaign's currency, at the Credit product's default-variant price when paid out. The transaction snapshots that price. If the budget runs short, redemptions wait as *Pending*, are retried, and the campaign shows a warning. Only the funder can activate or resume the campaign; any admin can pause or end it. |
| 9 | **Limits** | An **optional maximum number of redemptions per campaign**. A rule firing takes all of its redemptions or none. If they don't all fit, they're recorded as *Declined: limit reached*. (A money cap such as "spend at most 5,000 AUD" is a possible alternative. The funder's budget already caps spending.) |
| 10 | **Which events count** | **Only events that happen while the campaign is Active and within its dates.** Nothing is retroactive. The engine checks the campaign's **status history**, so an event that happened during a pause never matches, however late it's evaluated. |
| 11 | **Pause and End** | **Pause** stops new events matching and stops payouts until it's resumed. **End** stops new events matching, but redemptions already earned are **still paid**, because those consumers qualified while it was promised. An admin can **cancel** a Pending redemption. |
| 12 | **Register-page banner** | It needs an **anonymous** PublicSite endpoint (`[AllowAnonymous]` on that one action) that returns only public marketing fields. **Your explicit approval is needed.** Without it, consumers first see the offer on their dashboard after signing up. |

## Data model

Everything is in `Database.Cms` (`cms_blazor`), next to the transactions a redemption writes,
plus one new column in `cms_consumer`.

```mermaid
erDiagram
    CAMPAIGNS ||--o{ CAMPAIGN_STATUS_HISTORIES : "status over time"
    CAMPAIGNS ||--o{ CAMPAIGN_RULES : "has"
    CAMPAIGN_RULES ||--o{ CAMPAIGN_RULE_CONDITIONS : "all must hold"
    CAMPAIGN_RULES ||--o{ CAMPAIGN_REWARD_EVENTS : "fire when it matches"
    CAMPAIGN_REWARD_EVENTS ||--o{ REWARD_REDEMPTIONS : "issues"
    CAMPAIGN_TRIGGER_EVENTS ||--o{ REWARD_REDEMPTIONS : "earned by"
    REWARD_REDEMPTIONS |o--o| TRANSACTIONS : "paid out by"

    CAMPAIGNS {
        uuid Id PK
        string Code UK "never changes"
        string Name
        string CurrencyCode "what the funder pays in"
        uuid FunderId "FK-less back-office admin"
        string FunderFullName "snapshot"
        datetime StartsAt
        datetime EndsAt "null = until ended"
        int MaxRedemptions "null = no limit"
        int IssuedRedemptions "counter, the limit's gate"
        string Status "Draft Active Paused Ended"
    }
    CAMPAIGN_STATUS_HISTORIES {
        uuid CampaignId FK
        string Status
        datetime ChangedAt
    }
    CAMPAIGN_RULES {
        uuid Id PK
        uuid CampaignId FK
        string Name
        string TriggerType "what it reacts to"
        int Priority "UK with CampaignId"
    }
    CAMPAIGN_RULE_CONDITIONS {
        uuid Id PK
        uuid RuleId FK
        string Field "from the catalogue"
        string Operator
        string Value "normalised text or JSON list"
    }
    CAMPAIGN_REWARD_EVENTS {
        uuid Id PK
        uuid RuleId FK
        string Name
        string RewardType "GrantCredits"
        decimal Points "whole, CHECK > 0"
        bool OncePerConsumer
    }
    CAMPAIGN_TRIGGER_EVENTS {
        uuid Id PK
        string TriggerType
        string SourceType
        uuid SourceId "UK with TriggerType"
        uuid ConsumerId "FK-less"
        datetime OccurredAt
        jsonb Facts "what conditions read"
        string Status "Pending Evaluated"
    }
    REWARD_REDEMPTIONS {
        uuid Id PK
        uuid RewardEventId FK
        uuid TriggerEventId FK "UK with RewardEventId"
        uuid CampaignId FK
        uuid RuleId FK
        uuid ConsumerId "FK-less"
        string ConsumerEmail "normalised snapshot"
        decimal Points "snapshot"
        string Status "Pending Granted Declined Cancelled"
        uuid TransactionId FK "set exactly when Granted"
    }
```

- **`Campaigns`**: the set-up. `IssuedRedemptions` is a counter that only moves through a
  conditional `ExecuteUpdate` (`WHERE IssuedRedemptions + n <= MaxRedemptions`), the same gate the
  balances use. So two evaluations can't both use the last slot.
- **`CampaignStatusHistories`**: append-only, one row per status change, like
  `TransactionHistories`. It's what decision 10 checks.
- **`CampaignRules`**: `Priority` is unique within the campaign, so "first match" is well defined.
- **`CampaignRuleConditions`**: `Field` and `Operator` are enums from the fixed **condition
  catalogue** below, never free-form expressions. `Value` is validated and normalised when saved
  (canonical role names, lower-case domains, UTC dates) and holds a JSON array for list operators.
- **`CampaignRewardEvents`**: `RewardType` is `GrantCredits` only for now, with a whole number of
  `Points`.
- **`CampaignTriggerEvents`**: one row per thing a consumer did that rules can react to, shared by
  every campaign. It's unique on `(TriggerType, SourceId)`, so recording the same registration or
  purchase twice is harmless. `Facts` is a snapshot of what the conditions read (role, email
  domain, amounts), completed when the event is evaluated, so it stays auditable afterwards.
- **`CampaignTriggerCursors`** (not drawn): one row per discovered trigger type, holding how far
  discovery has read (`DiscoveredUntil`).
- **`RewardRedemptions`**: one row per reward event per triggering event. The unique index
  `(RewardEventId, TriggerEventId)` enforces decision 3's *one redemption per reward event*.
  - *Once per consumer* is enforced by two more nullable columns, `OncePerConsumerId` and
    `OncePerConsumerEmail`. They're set only for once-per-consumer reward events, and each has a
    unique index with `RewardEventId`. Postgres allows many NULLs, so repeatable rewards aren't
    constrained.
  - A CHECK keeps `Status = Granted` exactly when `TransactionId` is set.
- **`ConsumerIdentityEntity.RegistrationSource`** in `cms_consumer`: Identity's `Register` sets
  `PublicSite`, and the admin create-consumer handler sets `BackOffice`. Existing consumers are
  backfilled: a consumer with consent rows (only self-registration writes them) is `PublicSite`,
  the rest `BackOffice`.
- **New enums** (stored as strings, each with `[JsonConverter]`): `CampaignStatus`,
  `CampaignTriggerType`, `CampaignConditionField`, `CampaignConditionOperator`, `RewardType`,
  `RewardRedemptionStatus`, `TriggerEventStatus`. Also `TransactionType.Reward` and
  `TransactionReferenceType.RewardRedemption`.

## The condition catalogue

A single definition in code (`CampaignConditionCatalogue`) says which operators each field accepts
and what values are valid; which fields a trigger offers is that trigger's own definition
(`ICampaignTrigger.Definition`, revised 2026-10-03). Three things use them:
- saving a rule, which rejects an unknown combination with a 400;
- the evaluator;
- `GET /api/campaigns/v1/catalogue`, which the BackOffice rule editor is built from, so the page and
  the API can't drift apart.

| Field | Reacts to | Operators | Value |
| --- | --- | --- | --- |
| **Phase 1** | | | |
| `ConsumerRole` | every trigger | is, is not, is any of, is none of | NDISParticipant, NDISProvider, NDISSupportCoordinator |
| `EmailDomain` | every trigger | is, is any of, is none of | domains, lower-cased, without `@` |
| `OccurredAt` | every trigger | before, after | a date and time (UTC), e.g. an early-bird tier |
| **Phase 2** | | | |
| `DaysSinceRegistration` | estimation, credit purchase | at most, at least | whole days |
| `EstimationOrdinal` | estimation purchased | is, at most, at least | the consumer's *n*th paid estimation (1 = first) |
| `EstimationCost` | estimation purchased | at least, at most | credits |
| `PurchasePoints` | credit purchase completed | at least, at most | points |
| `PurchaseCurrency` | credit purchase completed | is, is any of | active real currencies |
| `PurchaseChannel` | credit purchase completed | is | bought by the consumer · sold by an admin |

A `Reward` transaction never counts as a credit purchase, so a reward can't trigger another reward.

## How it runs

```mermaid
sequenceDiagram
    participant C as Consumer
    participant I as Identity.WebApi
    participant P as CampaignProcessor (BackOffice, every minute)
    participant CMS as cms_blazor
    C->>I: register (email already verified)
    I->>I: create consumer, RegistrationSource = PublicSite
    Note over P: 1. Discover
    P->>I: (cms_consumer) PublicSite registrations since the cursor
    P->>CMS: record ConsumerRegistered trigger events, move the cursor
    Note over P: 2. Evaluate each Pending trigger event, oldest first
    P->>CMS: claim it (Pending → Evaluated, conditional update)
    P->>CMS: campaigns Active at OccurredAt and within their dates
    P->>CMS: per campaign, rules for this trigger by priority → first whose conditions all hold
    P->>CMS: issue one redemption per reward event (limit and once-per-consumer gates)
    Note over P: 3. Pay out each Pending redemption of a non-paused campaign
    P->>CMS: ONE transaction: claim it, debit the funder's budget, credit the points,<br/>write the Reward transaction, party, Budget payment, history and both ledger rows
    Note over P,CMS: Budget short: the redemption stays Pending and the next run retries
```

- **`CampaignProcessor`** (`BusinessCommands/BackOffice/Campaigns/BackgroundJobs`):
  - It carries `[Queue("default")]` and `[DisableConcurrentExecution]`.
  - It's registered as the codebase's **first recurring job** at BackOffice start-up, with id
    `campaign-processor` and the schedule `Campaigns:ProcessorCron` (every minute by default, `never`
    to switch it off).
  - It runs the three steps in order. Each step is also a service that *Process now* calls directly.
- **Discovery** runs only for triggers that some Active campaign reacts to, starting from the
  later of the cursor and the earliest such campaign's start. It re-reads a few minutes of overlap,
  which the unique index makes harmless.
- **Evaluation** is a pure part and a data part:
  - `CampaignConditionEvaluator` is a function of the conditions and the facts, easy to test
    exhaustively.
  - The rest is data access: the consumer's facts are read from `cms_consumer` and snapshotted onto
    the event, and campaigns are matched against their status history.
  - A deleted consumer's event is marked Evaluated with nothing issued.
- **Payout** reuses the money code as it is:
  - `FindSellableAsync(Credit, default, campaign currency)` prices the points.
  - `LedgerMovementAsync` gives each side's figure.
  - `TryDebitAsync` takes the price from the funder's *available* budget.
  - `CreditAsync` credits the points.
  - The redemption's own `Pending → Granted` conditional update is the claim. If two runs race, one
    moves money and the other writes nothing.
  - The funder is recorded as the acting user, because a job has no `HttpContext`.
- **Concurrency without locks**, so *Process now* is safe alongside the schedule. Each gate is a
  conditional update or a unique index:
  - claiming an event;
  - the campaign limit counter;
  - once-per-consumer;
  - claiming a payout.
- **Phase 2 triggers** are recorded atomically (each an `ICampaignTrigger` deriving
  `CampaignTriggerBase`: nothing to discover, its own facts added in `AddFactsAsync`):
  - `StoreEstimationCommandHandler` writes `EstimationPurchased` (PublicSite host) in the purchase's
    own transaction.
  - `UpdateTransactionStatusCommandHandler` writes `CreditPurchaseCompleted` when a credit sale or
    purchase to a consumer completes (BackOffice host).
  - Both go through one shared `CampaignTriggerRecorder` in `BusinessCommands/Extensions`, generic
    over the identity type like `PartyLedgerExtensions`. So the trigger-event repository is
    registered for both identity types.

## Campaign lifecycle

```
Draft ──activate──▶ Active ──pause──▶ Paused ──resume──▶ Active
  │  ▲                │                  │
delete clone         end ──────────────▶ Ended ◀── end
```

- **Activate** (funder only) refuses in any of these cases:
  - the campaign has no rule, or a rule has no reward event;
  - the dates are invalid, or `EndsAt` has passed;
  - another rule has the same priority;
  - the Credit default variant isn't priced in the campaign's currency;
  - the funder's budget doesn't hold that currency.
- **Resume** is funder-only. **Pause**, **end** and **cancel a pending redemption** are open to any
  admin, since stopping spending is always safe.
- A campaign whose `EndsAt` passes is marked Ended by the processor.
- **Delete** works on Drafts only (hard delete, with its rules). **Clone** copies any campaign into
  a new Draft.
- Every status change writes a `CampaignStatusHistories` row.

## API

**BackOffice.WebApi**, `api/campaigns/v1`, class-level `[CmsBackOfficeAuthorize(Admin)]`:

| Endpoint | Purpose |
| --- | --- |
| `GET /catalogue` | Triggers, their condition fields, operators and allowed values; the rule editor's source |
| `GET /` · `GET /{id}` | List, and one campaign with its rules, conditions, reward events and totals (issued, granted, pending, declined; credits granted and money spent; the funder's available budget in the campaign currency) |
| `POST /` · `PUT /{id}` · `DELETE /{id}` | Create a Draft (the funder is the caller) · edit within decision 7 · delete a Draft |
| `POST /{id}/rules` · `PUT /{id}/rules/{ruleId}` · `DELETE /{id}/rules/{ruleId}` | A rule is saved **whole**: name, trigger, priority, conditions and reward events together. Drafts only. |
| `POST /{id}/activate` · `/pause` · `/resume` · `/end` · `/clone` | Lifecycle |
| `GET /{id}/redemptions` · `POST /{id}/redemptions/{redemptionId}/cancel` | Redemptions, paginated and filterable by status and rule · cancel one that's still Pending |
| `POST /process` | *Process now*: discover, evaluate and pay out once, and return what it did |

**PublicSite.WebApi**, `api/campaigns/v1`:

| Endpoint | Access | Purpose |
| --- | --- | --- |
| `GET /mine` | `[CmsPublicSiteAuthorize]` | The caller's own redemptions (Pending or Granted), for the dashboard |
| `GET /registration-offer` | `[AllowAnonymous]` on this action, **only if decision 12 is approved** | Active campaigns with a registration rule: name, description, end date and the largest reward a new consumer could earn |

Identity.WebApi changes by one line: `Register` sets `RegistrationSource = PublicSite`.

## UI

- **BackOffice.WebUI**, a new *Campaigns* page and nav link:
  - **list**: status badge, dates, funder, currency, issued/limit;
  - **editor**: campaign fields, then a rule list. Each rule is a card with its trigger, priority,
    condition rows (field → operator → value, each drop-down fed by `/catalogue`) and reward-event
    rows (name, points, once per consumer). It's read-only once Active.
  - **detail**: lifecycle buttons, *Clone*, *Process now*, the low-budget warning, and a
    redemptions table (consumer, rule, reward event, points, status, transaction) with *Cancel* on
    Pending rows.
- **PublicSite.WebUI**:
  - the dashboard shows "Your welcome credits are on their way" while a redemption is Pending;
  - the credit history names the reward ("Reward: Spring welcome — Welcome credits");
  - `Register.razor` shows the banner if decision 12 is approved.

## Migrations

- `Database.Cms` **`AddCampaigns`**: the seven tables above plus `CampaignTriggerCursors`, with
  their indexes, CHECKs and foreign keys. It's additive.
- `Database.ConsumerIdentity` **`AddConsumerRegistrationSource`**: the column and its backfill.

## Build order

Each step builds on the previous one and ends green.

1. Entities, configurations, both migrations, and the repository chain for each new entity. Only
   the trigger-event and redemption repositories are needed on the PublicSite side. (Skills:
   `ef-migrations`, `add-cqrs-feature`.)
2. `CampaignConditionCatalogue`, validation, and `CampaignConditionEvaluator`, with function tests.
3. Admin CRUD, rule save, lifecycle with status history, and `/catalogue`.
4. `RegistrationSource` in Identity and the consumer admin handler; discovery with its cursor.
   (Skills: `consumers`, `consumer-registration-verification`.)
5. Evaluation and issuing: status-history matching, first match by priority, limit counter,
   once-per-consumer.
6. Payout through the `Reward` transaction. (Skills: `transactions-payment-methods`, `budgets`,
   `consumer-credits`.)
7. The recurring job and *Process now*. (Skill: `hangfire-background-jobs`.)
8. PublicSite `GET /mine`, plus the banner endpoint if approved.
9. Both UIs. (Skill: `blazor-webui`.)
10. Docs: a new `campaigns` skill, and a CLAUDE.md skill-index row.
11. **Phase 2**: the two recorded triggers and their condition fields.

## Tests

- **Function tests** (`FunctionTestFixture`, in-process):
  - the evaluator over every field and operator;
  - first match by priority, and the catch-all rule;
  - status-history matching, so an event during a pause never matches;
  - the limit taking all of a rule's redemptions or none;
  - once-per-consumer, by id and by email;
  - re-running discovery and evaluation issues nothing twice;
  - a short budget leaves redemptions Pending and later pays them.
- **E2E**:
  - One round-trip fact for `CampaignsController` covering every endpoint:
    - a rule saved whole, and a rule with an invalid field/operator/value refused;
    - the lock after activation;
    - a non-funder can't activate;
    - clone, cancel, and non-admin 403.
  - **Registration earns the tiered reward.** Two consumers self-register through the real OTP
    flow, a provider and a participant. *Process now* pays 300 (two redemptions) and 200. The test
    checks the credit ledgers, the funder's budget Outgoing rows at the Credit price in the campaign
    currency, and `Reward` transactions that are Completed and reference their redemptions.
  - **Not eligible**: an admin-created consumer, and one who registered before activation.
    Re-running changes nothing.
  - PublicSite `GET /mine`, and the banner endpoint if approved (anonymous 200, 404 when nothing
    runs).
- **Isolation**: the fixture sets `Campaigns__ProcessorCron=never`. Campaign facts use their own
  funded admin and end their campaigns in a `finally`.
- **bUnit**: the rule editor sends the right body and disables fields once Active; the
  redemptions table and the low-budget warning.

## Verification

1. The build is clean, and IDE0005 shows only the two existing warnings.
2. Review both migrations against a fresh database: the tables, unique indexes, CHECKs and the
   backfill.
3. Rebuild the stack. `migrate` exits 0, and `campaign-processor` appears in
   `GET /api/hangfire/v1/recurring-jobs`.
4. The E2E and bUnit suites pass.
5. By hand:
   - build the two-rule example and activate it;
   - register a provider and a participant, and within about a minute see 300 and 200 credits;
   - pause, register again, resume, and confirm the paused-time registration never matches.

## Not in this plan

- **Other reward types** (a free or discounted estimation, a voucher). `RewardType` leaves room.
- **Conditions across events** ("the third purchase this month"), per-reward-event limits, and
  exclusivity between campaigns.
- **Reversing a granted redemption.** There's no reversal flow yet (`Void`), so a payout is final.
- **Emailing or notifying** consumers when a reward lands.
