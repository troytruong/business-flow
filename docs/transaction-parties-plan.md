# Record credit deposits as admin-account → consumer-account transactions

## Context

An admin must be able to deposit credits to **any** consumer, and the transaction must record the
two parties as **back-office admin account → consumer account**.

Today it can't. `TransactionPartyEntity.FromConsumerId` and `TransactionPaymentEntity.PayerId`
are real foreign keys to `AspNetUsers` in `cms_consumer`, so the paying party **must** be a
consumer. `DepositConsumerCreditCommandHandler` works around this by making the payer whoever owns
the chosen payment method — always a consumer, because `PaymentMethodEntity.ConsumerId` is an FK
too. An earlier attempt solved this with a `BackOfficeConsumerEntity` giving each admin a consumer
"alter ego"; that was removed as the wrong model. The admin is currently recorded only implicitly,
via `BaseEntity.CreatedBy` audit stamping — an untyped, unnamed id, not a business party.

Outcome: a transaction's parties become **typed** (admin or consumer), admins can own payment
methods, and the admin's identity is snapshotted onto the transaction so history reads without a
cross-database lookup.

## Design decisions (settled)

- **Typed party columns**, extending the existing `(ReferenceEntityId, ReferenceEntityType)`
  convention on `TransactionEntity`. Cross-database FKs are impossible here, so the consumer FKs on
  the party/payer/owner columns go away.
- **Admins own payment methods**, so "admin chooses a payment method to pay with" still holds.
- **Snapshot id + name**, following `EstimationEntity.Owner*` (`src/CmsBlazor.Database.Cms/Entities/EstimationEntity.cs`).
- **No cross-database validation is needed.** An admin-owned payment method is always the *calling*
  admin's own, and `IIdentityContext<BackOfficeIdentityEntity>.CurrentUser` gives both `Id` and
  `FullName` from the already-validated JWT. This avoids injecting two unit-of-works into one
  handler — a combination with no precedent in the codebase.
- ~~**Entity/table name `TransactionConsumerEntity`/`TransactionConsumers` is kept**~~ — reversed
  after review: renamed to `TransactionPartyEntity`/`TransactionParties`, since a row holding an
  admin on one side is not "a transaction consumer". The cascade through the plumbing was accepted.
- **The migration is regenerated, not altered.** Nothing here is committed yet (last commit
  `05197c4` predates the whole feature), so the new shape becomes the original shape — no rename or
  backfill SQL, no data-loss warnings.

### Accepted tradeoff

Dropping those FKs means the database no longer guarantees a party id resolves to a real row. Code
validates the recipient consumer in the deposit handler, and `ConsumerCreditEntity.ConsumerId` is
still a real FK — so crediting a nonexistent consumer still fails at the database.

`PaymentMethods.ConsumerId` also currently cascades on consumer delete; that goes away. In practice
it never fired (consumer deletion is a *soft* delete via `BaseDataExecution.RemoveAsync`) and it was
latently wrong anyway — a real cascade would have tried to delete rows that `TransactionPayments`
deliberately `Restrict`s against. What genuinely changes is the **hard**-delete paths
(`DeleteAsync`/`ExecuteDeleteAsync`, raw SQL, test cleanup): those will now orphan payment-method and
party rows instead of being blocked by the database.

Names are snapshotted on `TransactionParties` only, not on `TransactionPayments` or
`PaymentMethods`. Rendering "method owner" for an admin therefore needs a cross-database lookup —
accepted deliberately, because the party row already carries the same admin's name and that is what
the transactions list displays.

Verified safe: no query Includes any of the four navigations being removed. `GetTransactionsQueryHandler`
and `GetTransactionByIdQueryHandler` only Include `TransactionParty`/`TransactionPayment`/`Histories`
off `TransactionEntity`, which is untouched.

## Changes

### 1. New enum

`src/CmsBlazor.Database.ConsumerIdentity/Enums/PartyType.cs` — `Consumer`, `BackOfficeUser`. Needs
`[JsonConverter(typeof(JsonStringEnumConverter))]` (CLAUDE.md requires it on entity-level enums;
the DB string conversion is automatic via `ApplyEnumToStringConversions`). One enum serves all three
uses below, as `TransactionStatus` is already reused by two entities.

### 2. Entities — `src/CmsBlazor.Database.ConsumerIdentity/Entities/`

| Entity | Change |
| --- | --- |
| `PaymentMethodEntity` | `ConsumerId` → `OwnerId` + `OwnerType`; drop the `Consumer` navigation |
| `TransactionPartyEntity` | `FromConsumerId`/`ToConsumerId` → `FromPartyId`+`FromPartyType`+`FromPartyFullName` / `ToPartyId`+`ToPartyType`+`ToPartyFullName`; drop both consumer navigations |
| `TransactionPaymentEntity` | add `PayerType`; drop the `Payer` navigation |

Name columns use the `*FullName` suffix to match the existing convention
(`EstimationEntity.OwnerFullName`, `EstimationSharedConsumerEntity.ConsumerFullName`).

### 3. `ConsumerIdentityDbContext.OnModelCreating`

Drop the `HasOne(...)` blocks for the four removed navigations. Replace the single-column indexes
with composite pairs — but **id-leading, not type-leading**:

- `PaymentMethods`: `{OwnerId, OwnerType}`
- `TransactionParties`: `{FromPartyId, FromPartyType}` and `{ToPartyId, ToPartyType}`; the two
  `*FullName` columns `IsRequired().HasMaxLength(256)` (matches `ConsumerIdentityEntity.FullName`)
- `TransactionPayments`: `{PayerId, PayerType}`

Ordering matters: `GetTransactionsQueryHandler` filters by **consumer id alone** (`consumerId`
matching either side), so a type-leading index could not serve it. This deliberately differs from
`{ReferenceEntityType, ReferenceEntityId}` — that one is type-leading because its only caller always
supplies the type.

Keep every `TransactionId` relationship exactly as-is (one-to-one, Cascade, unique index).

### 4. Handlers — `src/CmsBlazor.BusinessCommands/BackOffice/Transactions/`

**`Commands/DepositConsumerCreditCommandHandler.cs`** — inject `IIdentityContext<BackOfficeIdentityEntity>`.
Payer is still the chosen method's owner, now typed. Resolve `(payerId, payerType, payerFullName)`
**once** and write it to both the party row and the payment row, so the two can't drift:
- `OwnerType == BackOfficeUser` → require `OwnerId == CurrentUser.Id`, else return **NotFound**
  (don't reveal another admin's method). Name from `CurrentUser.FullName`, coalesced — it can be empty.
- `OwnerType == Consumer` → look the payer up via `ConsumerRepository`, which also supplies the
  existence check the dropped FK used to give for free. The self-deposit guard applies **only** here.
- Recipient is always `ToPartyType = Consumer`; replace the existing `AnyAsync` existence check with
  a `Select(c => new { c.Id, c.FullName })` projection, since the name is now needed anyway. Write
  `PayerType` on the payment row.
- **Read `CurrentUser` inside the `try`.** `BackOfficeIdentityContext.CurrentUser` throws
  `InvalidOperationException` when unavailable; read outside the try it escapes as an unhandled 500
  instead of this feature's error envelope.

**`Commands/UpdateTransactionStatusCommandHandler.cs`** — read `party.ToPartyId`, and require
`party.ToPartyType == PartyType.Consumer` before crediting. Guard **both** the `creditsLand` flag and
the pre-transaction `credit` read with that same condition — if they diverge, a deposit to an admin
still tries to write `ConsumerCreditEntity`, whose `ConsumerId` is a real FK, and fails at
`SaveChangesAsync`.

**`Commands/CreatePaymentMethodCommandHandler.cs`** — inject `IIdentityContext<...>`.
`BackOfficeUser` → owner is the caller (any supplied id ignored); `Consumer` → keep the existing
consumer-exists check.

**`Commands/DeletePaymentMethodCommandHandler.cs`** — currently has **no** ownership check at all.
Add one, symmetric with the deposit rule: an admin-owned method may only be deleted by its owner.
Otherwise "you may only spend your own method" is contradicted by "anyone may delete it".

**Queries** — `GetPaymentMethodsQuery` takes `(PartyType OwnerType, Guid OwnerId)`; add a
parameterless `GetMyPaymentMethodsQuery` for the caller's own admin-owned methods.

### 5. Requests / DTOs

- `CreatePaymentMethodRequest`: add `OwnerType`; `ConsumerId` used only when `OwnerType == Consumer`.
- `PaymentMethodItemResult`: `ConsumerId` → `OwnerId` + `OwnerType` (string).
- `TransactionItemResult`: the two consumer ids → the six party fields, plus `PayerType`. Renaming
  these is the point, not incidental — leaving `FromConsumerId` on a column that now holds an admin
  id would reproduce exactly the mislabelling this change exists to fix.
- `Models/Responses/DTOs/Transformations/TransactionTransformationExtensions.cs` — map the new fields.

### 6. Controllers

- `PaymentMethodsController`: add `GET mine` (caller's admin-owned methods). **Note:** this is not
  the `/mine` deleted earlier — that one resolved a consumer link; this filters
  `OwnerType=BackOfficeUser, OwnerId=caller`. Keep `GET consumers/{consumerId:guid}`, `POST`, `DELETE`.
- `TransactionsController`: fix the stale comment on lines 34–35 (still claims the deposit is funded
  by "the calling admin's own linked consumer account").

### 7. WebUI — `src/CmsBlazor.BackOffice.WebUI/`

- `Models/ConsumerDto.cs` — mirror the DTO changes; `CreatePaymentMethodRequestDto` gains `OwnerType`.
- `Services/BackOfficeApiClient.cs` — add `GetMyPaymentMethodsAsync`; `CreatePaymentMethodAsync`
  takes an owner type.
- `Components/Pages/Consumers.razor` — "Fund from" select gains **"My back-office account"** as the
  first and default option, ahead of the consumer list; the method load branches on that choice.
  "Add a payment method" target select gains the same option. The transactions table shows party
  **names** with an Admin/Consumer badge instead of today's raw GUIDs.

### 8. Docs

Add `Transactions` and `PaymentMethods` to the BackOffice feature-map bullet in `CLAUDE.md` and to
the BackOffice list in `.github/copilot-instructions.md`, with a short note on the typed party model
and the pending→completed credit rule.

## Migration (regenerate)

Postgres publishes **5433**, so `dotnet ef database update` needs `--connection` (the design-time
factory hardcodes 5432). `migrations remove` refuses while a migration is still applied, hence the
revert first. The stack is currently **down** (0 containers) — bring it up before starting.

Two gotchas, both hit earlier in this session:
- `dotnet ef migrations remove` takes **no** `--connection` flag, so it tries the factory's 5432 and
  prints `An error occurred using the connection to database ... tcp://localhost:5432`. It then
  removes the migration anyway. That error is expected, not a failure — but it also means the tool
  can't verify the migration is unapplied, which is exactly why steps 1 and 3 must revert first.
- Verified precondition for regenerating: HEAD is still `05197c4` and all three migrations
  (`AddTransactionsAndPaymentMethods`, `AddBackOfficeConsumers`, `RemoveBackOfficeConsumers`) are
  still **untracked**. If that ever stops being true, switch to an additive alter-migration instead —
  rewriting a committed migration is not safe.

1. `dotnet ef database update 20260915162839_SyncConsumerIdentityModel --project src/CmsBlazor.Database.ConsumerIdentity --connection "Host=localhost;Port=5433;Database=cms_consumer;Username=postgres;Password=123456"`
2. `dotnet ef migrations remove --project src/CmsBlazor.Database.ConsumerIdentity` (drops `AddTransactionsAndPaymentMethods`)
3. Revert `cms_backoffice` to `20260801175257_SeedBackOfficeAdmin` (connection `Database=cms_backoffice`) and `migrations remove` **twice** — collapsing the `AddBackOfficeConsumers` + `RemoveBackOfficeConsumers` pair to nothing, since it adds and then drops the same table. Self-check: afterwards `src/CmsBlazor.Database.BackOfficeIdentity/` should have no untracked migrations — that DB ends up untouched by this feature. Its `ModelSnapshot` will still show a one-line diff (`ProductVersion` 10.0.10 → 10.0.12), which is left over from the earlier package upgrade, not from this work.
4. Make all the edits above.
5. Re-add one migration: `dotnet ef migrations add AddTransactionsAndPaymentMethods --project src/CmsBlazor.Database.ConsumerIdentity`.
6. **Review the scaffold** before applying: five tables created, the four composite indexes present
   and id-leading, and **no** FK from `PaymentMethods.OwnerId`, `TransactionParties.*PartyId` or
   `TransactionPayments.PayerId` to `AspNetUsers`. Because this is a fresh `CreateTable`, none of the
   `RenameColumn`-vs-`DropColumn` hand-correction or `defaultValue: ""` enum-poisoning traps that an
   alter-migration would have hit can arise.
7. `dotnet ef database update` for both projects (or just let `up-cmsblazor`'s `migrate` service do it).

No `ChangedTrackings` work: rows written before this carry the old JSON keys and should be left
alone. (Unrelated pre-existing quirk worth knowing: `SerializeChangedValues` uses `JsonConvert`, so
enums land there as ordinals rather than names — true of every enum in the repo, not something this
introduces.)

## Tests — `tests/CmsBlazor.E2E.Tests/BackOffice/TransactionsControllerTests.cs`

Update the two existing facts for the renamed DTO fields, then add:

- **Admin-funded deposit (the headline case).** Create an admin-owned method
  (`ownerType: "BackOfficeUser"`), deposit into a consumer, assert `FromPartyType == "BackOfficeUser"`,
  `FromPartyId` is the seeded admin's id, `FromPartyFullName` is non-empty, `ToPartyType == "Consumer"`;
  then complete it and assert the consumer's balance moved and the credit ledger explains it.
- **`GET /api/paymentmethods/v1/mine`** returns only the caller's admin-owned methods.
- **Caller-only attribution**: creating with `ownerType: "BackOfficeUser"` plus some other id still
  attributes the method to the caller.

Note: the "another admin's method → 404" guard is **unreachable over HTTP**, precisely because
creation is caller-only — so it stays a code-level invariant rather than an E2E fact.

## Verification

1. `dotnet build CmsBlazor.slnx` — 0 errors.
2. `dotnet format analyzers --diagnostics IDE0005 --verify-no-changes` — only the 2 pre-existing
   warnings in `ConsumerAdminContact/ConsumerPrivacyPolicyConsentHistoryRepository.cs`.
3. `./.claude/skills/up-cmsblazor/up.sh`, then confirm the `migrate` service exits successfully.
   (This has hit a transient BuildKit `EOF` crash on `publicsite-api` a few times — harmless, retry.)
4. `dotnet test tests/CmsBlazor.E2E.Tests` — currently 93; expect 96 with the new facts.
5. `dotnet test tests/CmsBlazor.BackOffice.WebUI.Tests` — 3/3.
6. Manual browser pass at `http://localhost:5064` → Consumers → view a consumer: add an admin-owned
   payment method, deposit from "My back-office account", advance the transaction to Completed, and
   confirm the balance changes and the table shows party names. `Consumers.razor` has no bUnit
   coverage, so this is the only check on the new markup.
