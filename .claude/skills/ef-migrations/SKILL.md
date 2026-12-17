---
name: ef-migrations
description: Add or change an EF Core migration, seed data via embedded SQL, or work with any of CmsBlazor's three PostgreSQL databases (cms_blazor, cms_backoffice, cms_consumer). Use when an entity or its configuration changes, when adding seed/master data, or when a migration history needs checking.
---

## The three databases

| Database | Project / `DbContext` | Connection key | Schema |
| --- | --- | --- | --- |
| `cms_blazor` | `Database.Cms` / `CmsDbContext` | `PostgresConnection` | `public` (+ Hangfire's own schema) |
| `cms_backoffice` | `Database.BackOfficeIdentity` / `BackOfficeIdentityDbContext` | `BackOfficeIdentityConnection` | `backoffice` |
| `cms_consumer` | `Database.ConsumerIdentity` / `ConsumerIdentityDbContext` | `ConsumerIdentityConnection` | `consumer` |

Each project has a `DbContexts/DesignTimeDbContextFactory.cs` with a hardcoded dev connection
string (`localhost:5432`, `postgres`/`123456`), so `dotnet ef` works without a running host.

## Commands

```bash
dotnet ef migrations add <Name> --project src/CmsBlazor.Database.Cms
dotnet ef migrations add <Name> --project src/CmsBlazor.Database.BackOfficeIdentity
dotnet ef migrations add <Name> --project src/CmsBlazor.Database.ConsumerIdentity
dotnet ef database update       --project src/CmsBlazor.Database.<Project>
# against the docker-compose stack (Postgres published on 5433, not 5432):
dotnet ef database update --project src/CmsBlazor.Database.Cms \
  --connection "Host=localhost;Port=5433;Database=cms_blazor;Username=postgres;Password=123456"
```

In Docker, migrations are applied only by the one-shot `migrate` service (`docker/migrate/`, EF
migration bundles); API containers never migrate themselves.

## Rules

- **Prefer `dotnet ef migrations add`.** If you must write one by hand (no SDK available), keep
  three files consistent: `<ts>_<Name>.cs` (Up/Down), `<ts>_<Name>.Designer.cs` (full target model
  at that point), and `<Context>ModelSnapshot.cs` (identical model edits). Timestamps must sort
  after the latest existing migration.
- **Never edit an applied migration.** A past in-place table rename left constraint/index names
  behind and forced a full history squash of `Database.Cms`. Let EF generate renames.
- Adding a `NOT NULL` column to a table that may have rows: add it with a placeholder default,
  backfill with `migrationBuilder.Sql(...)`, then add any unique index (see
  `AddConsumerClientId`, `AddConsumerConsentInteractionDate`).
- Enums are stored as `character varying(64)` member names automatically — don't configure them.
  `ChangedTrackings` is mapped centrally by `Core`'s `AddChangedTracking()`; editing that extension
  changes **all three** databases and needs three migrations.
- `has-pending-model-changes` doesn't prove a history is sound. After structural work, apply to a
  **fresh empty database** (drop/create, then `database update`) to replay every migration.

## Seed data via migration

- Put `create_*.sql` / `drop_*.sql` under `src/CmsBlazor.Core/Sql/<Area>/` (embedded resources)
  and load them with `CmsBlazor.Core.Utilities.Migration.ReadEmbeddedSql(...)` — `Up` runs
  `create_*`, `Down` runs `drop_*`. Always write both.
- Existing seeds: `AddChangedTrackingProcedure` (all three DBs), `SeedBackOfficeAdmin`
  (5 roles + `admin@ndispricingtool.local` / `Admin@12345`), `SeedWebUiPartners` (the two WebUI
  partner rows — must stay in sync with each WebUI's `Partner:*` config), `SeedNDISSupportBudgetTypes`,
  `SeedProductCatalogue` (`Database.Cms`, `Core/Sql/Products/` — currencies, unit/product types,
  the `ESTIMATION`/`CREDIT` products; see skill `product-catalogue`), `SeedBackOfficeAdminFund`
  (`Database.Cms`, `Core/Sql/Admin/` — the bootstrap admin's opening budget; see skill `budgets`)
  and `SeedWelcomeCampaign` (`Database.Cms`, `Core/Sql/Campaigns/` — the Active WELCOME campaign,
  200 credits per new consumer; see skill `campaigns`).
- `SeedProductCatalogue`, `SeedBackOfficeAdminFund` and `SeedWelcomeCampaign` are the exception to the duplication rule
  below: they ride migrations only, with **no** copy in `tests/E2ESeedData/` (the fixture applies
  migrations, so it gets them for free).
- Data-moving migrations (`ReplaceFundsWithBudgets`, `FundPaidSalesAndTransactionOnlyCredits`,
  `MoveConsumerCreditsToCms`) are the precedent for reshaping money data: carry every balance
  across with its ledger rows, and refuse (throw) rather than silently lose value.
- Seed SQL is **deliberately duplicated** in `tests/E2ESeedData/`; write new both-context seed
  data twice, don't point the E2E fixture at the embedded resource.
- Raw SQL bypasses auditing: supply `Id`/`CreatedDate`, schema-qualified quoted identifiers,
  enum values as member-name strings, `ON CONFLICT ... DO NOTHING` where idempotence is wanted.
