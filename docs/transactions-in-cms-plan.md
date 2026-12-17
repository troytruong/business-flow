# Plan: move transactions and funds into `Database.Cms`

Status: **approved and implemented** (with all five recommendations).

## Why

Today the money model is split across three databases:

| Tables | Database | Project |
| --- | --- | --- |
| `Transactions`, `TransactionParties`, `TransactionPayments`, `TransactionHistories`, `PaymentMethods` | `cms_consumer` | `Database.ConsumerIdentity` |
| `ConsumerCredits`, `ConsumerCreditHistories` | `cms_consumer` | `Database.ConsumerIdentity` |
| `BackOfficeFunds`, `BackOfficeFundHistories`, `BackOfficeFundReservations` | `cms_backoffice` | `Database.BackOfficeIdentity` |

A transaction between an admin and a consumer belongs to neither identity database, and because the
admin's funds sit in a different database from the transaction, **an admin-paid deposit cannot be
one database transaction**. That is what forced the current workaround: a per-transaction hold table,
an "admin side first, consumer side second" ordering, compensation when step two fails, "re-send
the status to finish a half-done completion", and a ban on consumers paying admins.

Moving every transaction and fund table into `cms_blazor` (`Database.Cms`, schema `cms`) makes it
the neutral middle ground between back-office users and consumers. With both balances and the
transaction in one database, **every deposit, completion and cancellation becomes a single atomic
database transaction**, and the whole workaround goes away.

## Decisions for you to confirm

| # | Decision | Recommendation |
| --- | --- | --- |
| 1 | Do the consumer credit tables (`ConsumerCredits`, `ConsumerCreditHistories`) move too? | **Yes.** They are the consumer side of the same money. If they stay in `cms_consumer`, every admin-to-consumer deposit still spans two databases and the workaround must stay. |
| 2 | What happens to existing `ConsumerCredits` data? | **Discard it.** Its migration is committed and pushed on this branch but is **not on `main`**, and `azure-pipelines.yml` deploys only `main`, so no deployed database has it. Only local dev databases do (the shared dev stack has 1 test row). Copying across databases would need `dblink` or a script in the migrate image, which isn't worth it for dev data. |
| 3 | Drop `BackOfficeFundReservations` and the two-step logic? | **Yes.** It only exists to make cross-database steps idempotent. In one database, a hold is `Reserved += amount` in the same transaction as the rows, exactly like the consumer side already works. |
| 4 | Lift the "a consumer can't pay an admin" rule? | **Yes.** Its only reason was the cross-database ordering. Your rule "admins are funded by other admins" is about where admin money comes from, and a consumer paying an admin (say, for a service) doesn't contradict it. Keep it only if you want it as business policy. |
| 5 | Unify the two ledgers into one party-typed `Funds` table? | **No, keep them parallel**, as you chose earlier. It's now technically easy, so it's worth noting as a possible follow-up. |

The rest of this plan assumes the recommendations. Changing 1 or 3 would reshape the plan, so tell
me before I start if you disagree with either.

## What we give up

- **Two real foreign keys.** `ConsumerCredits.ConsumerId` (to `AspNetUsers` in `cms_consumer`,
  cascade) and `BackOfficeFunds.BackOfficeUserId` (to `AspNetUsers` in `cms_backoffice`, restrict)
  become plain ids, the convention `EstimationEntity.OwnerId` already uses. Handlers already check
  that the consumer or admin exists before touching money, so behaviour doesn't change. Both
  consumers and admins are soft-deleted in practice, so the lost cascade never fired anyway.
- **The fund seed can't check that the admin exists**: it runs in `cms_blazor`, and the admin row is
  in `cms_backoffice`. It inserts the fund for the bootstrap admin's fixed id unconditionally. The
  only effect in an environment without that admin is an unreachable orphan row.

## Target shape

All in `Database.Cms`, schema `cms`:

- **Entities** move to `src/CmsBlazor.Database.Cms/Entities/`: `TransactionEntity`,
  `TransactionPartyEntity`, `TransactionPaymentEntity`, `TransactionHistoryEntity`,
  `PaymentMethodEntity`, `ConsumerCreditEntity` (drops its `Consumer` navigation),
  `ConsumerCreditHistoryEntity`, `BackOfficeFundEntity` (drops its `BackOfficeUser` navigation and
  `Reservations`), `BackOfficeFundHistoryEntity`. **Deleted:** `BackOfficeFundReservationEntity`.
- **Enums** move to `src/CmsBlazor.Database.Cms/Enums/`: `PartyType`, `PaymentType`,
  `PaymentMethodStatus`, `TransactionStatus`, `TransactionType`, `TransactionReferenceType`,
  `ConsumerCreditTransactionType`, `BackOfficeFundTransactionType`. **Deleted:**
  `BackOfficeFundReservationStatus`. The JSON and database values are unchanged (member names), so
  API clients see no difference.
- **Configuration** moves from `ConsumerIdentityDbContext`/`BackOfficeIdentityDbContext` into
  `CmsDbContext`, unchanged except for the dropped foreign keys: the same indexes (id-leading party
  indexes, unique `ConsumerId`/`BackOfficeUserId`), precision, and all four CHECK constraints.
- `TransactionEntity.ReferenceEntityId` could now be a real FK to `Estimations`, since both live in
  `cms_blazor`, but it stays FK-less: it's polymorphic by `ReferenceEntityType`.

## Changes

### 1. Unwind the uncommitted migrations first (order matters)

Four of the migrations are **untracked** and can simply be removed. Revert each database *while the
old migration files still exist*, then remove them, and only then edit entities (otherwise
`dotnet ef` fails with pending model changes):

| Database | Revert to | Remove |
| --- | --- | --- |
| `cms_consumer` | `20260915162839_SyncConsumerIdentityModel` | `AddConsumerCreditReserved`, `AddTransactionsAndPaymentMethods` |
| `cms_backoffice` | `20260801175257_SeedBackOfficeAdmin` | `SeedBackOfficeAdminFund`, `AddBackOfficeFunds` |

The committed `20260908000000_AddConsumerCredits` is **not touched**. Its tables are dropped by a new
migration (step 5). Both `database update` reverts need `--connection` for port 5433. Delete
`src/CmsBlazor.Core/Sql/Admin/{create,drop}_backoffice_admin_fund.sql`; step 5 recreates them for
the `cms` schema.

### 2. Move entities, enums and configuration

As in "Target shape". The namespaces change from `CmsBlazor.Database.{ConsumerIdentity,BackOfficeIdentity}.*`
to `CmsBlazor.Database.Cms.*`, so every file that uses them gets its `using`s updated.

### 3. Data access — `src/CmsBlazor.DataExecutionQueries/`

- Executions and repositories for the nine tables switch their `DbContext` to `CmsDbContext`.
  The `BackOfficeFundReservation` execution, repository and interface are deleted.
- All nine repositories move onto **`ICmsUnitOfWork<TUserIdentity>`**, off `IConsumerUnitOfWork`
  (transactions, payment methods, credits) and `IBackOfficeUnitOfWork` (funds).
- `ICmsUnitOfWork` is implemented by both a BackOffice and a PublicSite `CmsUnitOfWork`, so both
  need the repositories registered. The PublicSite side already has repositories for
  transactions, payment methods and credits (they get retargeted); it gains new ones for the two
  fund tables. PublicSite never uses them, but that mirrors how consumer credits are already
  registered on both sides. `FunctionTestFixture` registers through
  `AddPostgresDataExecutionQueries`, so it picks these up with no change.

### 4. Business logic — `src/CmsBlazor.BusinessCommands/BackOffice/`

- **One ledger engine.** `BackOfficeFundLedgerExtensions` and `ConsumerCreditLedgerExtensions`
  merge into `Transactions/Extensions/PartyLedgerExtensions.cs` on `ICmsUnitOfWork<BackOfficeIdentityEntity>`:
  `TryHoldAsync`, `ReleaseAsync`, `SettleOutgoingAsync`, `CreditAsync`, and `TryDebitAsync` (used by
  manual adjustments), each dispatching on `PartyType`. The rules stay the same:
  conditional `ExecuteUpdate` only, audit fields stamped by hand, and `BalanceAfter` re-read.
- **`CreateDepositCommandHandler`**: one `ExecuteInTransactionAsync` does the hold (either party
  type) and writes the four rows. The pre-generated id, the separate admin-side transaction and
  `ReleaseOrphanedHoldAsync` are all removed. It still reads consumer names from
  `IConsumerUnitOfWork` and admin names from `IBackOfficeUnitOfWork`; those are plain reads outside
  the transaction. Decision 4 removes the consumer-to-admin rejection.
- **`UpdateTransactionStatusCommandHandler`**: one transaction covering the conditional status
  move, the payment status, the history row, and then settle-both-sides or release. The two-step
  structure, the hold-status rejections and the "re-send to finish" behaviour go away. The two
  balance rows are updated in a fixed order (`BackOfficeFunds` before `ConsumerCredits`, then by
  id) so opposite transfers can't deadlock. The rollback-and-400 exception stays for balance drift.
- **`AdjustConsumerCreditCommandHandler`**, **`GetConsumerCredit[History]QueryHandler`**, the
  payment-method handlers and query extension, **`GetTransaction[s]QueryHandler`**, and
  **`GetBackOfficeFund[History]QueryHandler`** switch their money reads and writes to
  `ICmsUnitOfWork`. Existence and name checks stay on the identity units of work.

### 5. Migrations

| Project | New migration | Content |
| --- | --- | --- |
| `Database.Cms` | `AddTransactionsAndFunds` | Creates the nine tables in schema `cms`, with indexes and CHECKs. |
| `Database.Cms` | `SeedBackOfficeAdminFund` | Embedded SQL (`Core/Sql/Admin/create_backoffice_admin_fund.sql`): opening balance 1,000,000 for the bootstrap admin `dd7b7c75-…` plus its `Incoming` ledger row, idempotent via `ON CONFLICT`. |
| `Database.ConsumerIdentity` | `MoveConsumerCreditsToCms` | Drops `ConsumerCredits` and `ConsumerCreditHistories` from `cms_consumer`. `Down` recreates them empty. |

`Database.BackOfficeIdentity` ends up with **no** new migration; its snapshot goes back to just the
EF version annotation. The migrate service runs cms → backoffice → consumer, and the E2E fixture
applies all three, so both pick up the seed with no fixture change.

### 6. API, WebUI, tests

- **No API contract change.** Routes, request bodies and response shapes stay the same, so the
  BackOffice WebUI needs no change.
- **E2E**: the existing 101 facts should pass as they are, except the rejection fact, which
  asserts a consumer can't pay an admin. Under decision 4 that becomes a positive assertion: the
  consumer's credits go down and the admin's funds go up.
- Re-run the three manual concurrency races (overspend, five parallel completions, complete racing
  cancel). The guarantees now come from a single transaction plus the status gate instead of the
  hold row, so this is the check that it still holds.

### 7. Docs

- **`CLAUDE.md`**: rewrite "Transactions and payment methods", "Admin funds" and "Consumer
  credits" to say `Database.Cms` / `cms_blazor`. Remove the two-database ordering, the reservation
  table and the consumer-can't-pay-admin note. Note the FK-less ids. Move the seed row in the
  migrations table to `Database.Cms`.
- **`.github/copilot-instructions.md`**: remove the "two committed steps, admin side first" rule.
  Keep the conditional-`ExecuteUpdate` rule and add: money tables live in `Database.Cms` and a
  movement is one `ICmsUnitOfWork` transaction.
- `Architecture.md` doesn't describe these tables, so there's nothing to change there.
- `docs/transaction-parties-plan.md` and this file are working documents. Delete both before
  merging, since `CLAUDE.md` carries the durable version.

## Verification

1. `dotnet build CmsBlazor.slnx`: 0 errors. `dotnet format analyzers --diagnostics IDE0005
   --verify-no-changes`: only the two existing consent-repository warnings.
2. Review the three scaffolds before applying them. `AddTransactionsAndFunds` must only **create**
   tables and not alter existing `cms` ones. `MoveConsumerCreditsToCms` must drop only the two
   credit tables.
3. `./.claude/skills/up-cmsblazor/up.sh`, then check that `migrate` exits 0.
4. In `psql`, confirm the nine tables and five CHECKs exist in `cms_blazor.cms`, that none remain
   in `cms_consumer`/`cms_backoffice`, and that the seeded fund plus its ledger row are present.
5. `dotnet test tests/CmsBlazor.E2E.Tests` should pass 101 of 101. Rebuild the stack **first**:
   the suite reuses the stack's image tags and would otherwise test stale images.
6. `dotnet test tests/CmsBlazor.BackOffice.WebUI.Tests` should pass 3 of 3.
7. The three concurrency races against the dev stack: exactly one winner each, one ledger row per
   side, and `Reserved` back to 0.
