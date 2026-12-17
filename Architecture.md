# CmsBlazor — Architecture

> Accurate as of commit `f0e018a` — the estimation PDF export pipeline with SignalR push, the
> consumer forgot/change-password flows, and the three new integration projects (PuppeteerPdf,
> SignalR, Smtp), on top of the two Blazor Server front-ends (§3.9), the test suites (§9) and the
> Docker Compose stack (§10).
> Companion document: [.github/copilot-instructions.md](.github/copilot-instructions.md) (coding rules).
>
> **Uncommitted work is included below.** The working tree (which **builds cleanly**) carries
> two things beyond `f0e018a`, all treated as current here: *estimation sharing*
> (`EstimationSharedConsumerEntity`, assign/remove commands, an `EstimationEntity.ConsumerId` →
> `OwnerId` rename), and a completed data-layer
> refactor — `Context` is gone from the unit-of-work interfaces, `UpdateByModifiedStateAsync` is
> gone from `IDataExecutable`/`IBaseRepository`, and `BaseEntity` no longer assigns `Id` (that
> moved to `BaseDataExecution.AddAsync`). None of it is committed yet, so a fresh clone of
> `f0e018a` will not match this document until it is.

---

## 1. Overview

CmsBlazor is a headless/stateless Content Management System built on **.NET 10.0**. The back-end is composed of **17 projects** (the layered core, plus four `CmsBlazor.Integration.*` leaves — §3.5) organized into a strict, layered dependency hierarchy and exposed through **three independent Web API surfaces**:

| Surface | Project | Port (HTTP/HTTPS) | Responsibility |
| --- | --- | --- | --- |
| **Back-Office API** | `CmsBlazor.BackOffice.WebApi` | 5290 / 7065 | Authenticated CMS management — full CRUD |
| **Public Site API** | `CmsBlazor.PublicSite.WebApi` | 5291 / 7060 | Consumer-facing content + NDIS catalogue browsing and `Estimation` submission. **Mixed auth**: `Pages` is anonymous; the catalogue/`Estimation` controllers require a consumer token (§3.8) |
| **Identity API** | `CmsBlazor.Identity.WebApi` | 5292 / 7066 | Centralized auth: register, login, refresh, revoke |

Two **Blazor Server front-ends** consume those APIs over HTTP (§3.9). They hold **no project
references** — the back-end stays headless, and the UIs are ordinary API clients that happen to
live in the same repository:

| Surface | Project | Port (HTTP/HTTPS) | Consumes |
| --- | --- | --- | --- |
| **Back-Office UI** | `CmsBlazor.BackOffice.WebUI` | 5083 / 7041 | BackOffice API + Identity API |
| **Public Site UI** | `CmsBlazor.PublicSite.WebUI` | 5063 / 7156 | PublicSite API + Identity API |

Plus **two test projects** (§9). The solution therefore holds **21 projects**: 17 back-end +
2 WebUI under `src/`, and 2 under `tests/`.

Core architectural pillars: **CQRS** (MediatR), **Repository + Unit of Work**, **Execution Query** abstraction, **soft-delete + audit/changed-tracking**, **multi-database identity isolation**, and **per-domain JWT** with refresh-token rotation.

---

## 2. Solution Structure (18 Projects)

The 17 back-end projects form the layered core below. `CmsBlazor.BackOffice.WebUI` /
`CmsBlazor.PublicSite.WebUI` (§3.9) and the two `tests/` projects (§9) sit **outside** this
hierarchy — the WebUIs because they hold no project references at all, the test projects because
they depend inward only, and nothing depends on them.

```
CmsBlazor.Core                          (foundation — zero project references)
│
├── CmsBlazor.Database.Cms              (content DB: CmsDbContext, PageEntity, FileEntity, NDIS catalogue)
├── CmsBlazor.Database.BackOfficeIdentity (admin identity DB)
├── CmsBlazor.Database.ConsumerIdentity   (consumer identity DB)
│
├── CmsBlazor.Security                  (shared JWT/token/exception framework)
│   ├── CmsBlazor.BackOffice.Security   (admin identity context + token service)
│   └── CmsBlazor.PublicSite.Security   (consumer identity context + token service)
│
├── CmsBlazor.Storage                   (blob storage abstraction — IFileStorageService / Azure Blob)
│
│   (four leaf integration projects — one interface each, §3.5)
├── CmsBlazor.Integration.HangFireProvider (IHangFireService)
├── CmsBlazor.Integration.PuppeteerPdf     (IHtmlToPdfRenderer — headless Chromium)
├── CmsBlazor.Integration.SignalR          (IEstimationExportNotifier — export push)
├── CmsBlazor.Integration.Smtp             (IEmailSender — MailKit)
│
├── CmsBlazor.DataExecutionQueries      (Repository, UnitOfWork, ExecutionQuery)
│   └── CmsBlazor.BusinessCommands      (CQRS handlers, validations, DTOs)
│
├── CmsBlazor.BackOffice.WebApi         (admin REST API)
├── CmsBlazor.PublicSite.WebApi         (public REST API)
└── CmsBlazor.Identity.WebApi           (centralized auth REST API)

(no project references — HTTP clients of the above, §3.9)
CmsBlazor.BackOffice.WebUI              (Blazor Server admin console)
CmsBlazor.PublicSite.WebUI              (Blazor Server consumer site)

tests/ (§9)
CmsBlazor.E2E.Tests                     (xUnit + Testcontainers, real containers over HTTP)
CmsBlazor.BackOffice.WebUI.Tests        (bUnit component tests)
```

### 2.1 Project Reference Graph

| Project | References |
| --- | --- |
| **CmsBlazor.Core** | *(none)* |
| **CmsBlazor.Database.Cms** | Core |
| **CmsBlazor.Database.BackOfficeIdentity** | Core |
| **CmsBlazor.Database.ConsumerIdentity** | Core |
| **CmsBlazor.Security** | Core, Database.BackOfficeIdentity, Database.ConsumerIdentity |
| **CmsBlazor.BackOffice.Security** | Core, Database.BackOfficeIdentity, Security |
| **CmsBlazor.PublicSite.Security** | Core, Database.ConsumerIdentity, Security, Integration.Smtp *(the forgot-password flow lives here and emails OTPs/reset links — §5.1)* |
| **CmsBlazor.Storage** | *(none — leaf project; just the `Azure.Storage.Blobs` package)* |
| **CmsBlazor.Integration.HangFireProvider** | *(none — leaf project; just the `Hangfire.Core` package, for its storage-agnostic monitoring/management types)* |
| **CmsBlazor.Integration.PuppeteerPdf** | *(none — leaf; `PuppeteerSharp`)* |
| **CmsBlazor.Integration.SignalR** | *(none — leaf; ASP.NET `Hub`/`IHubContext` via `FrameworkReference`, plus `JwtBearer` for claim-name constants)* |
| **CmsBlazor.Integration.Smtp** | *(none — leaf; `MailKit`/`MimeKit`)* |
| **CmsBlazor.DataExecutionQueries** | Core, Database.Cms, Database.BackOfficeIdentity, Database.ConsumerIdentity, Security |
| **CmsBlazor.BusinessCommands** | DataExecutionQueries, Storage, all four Integration.* |
| **CmsBlazor.BackOffice.WebApi** | BusinessCommands, BackOffice.Security *(gets Storage/Integration.HangFireProvider transitively via BusinessCommands)* |
| **CmsBlazor.PublicSite.WebApi** | BusinessCommands, PublicSite.Security |
| **CmsBlazor.Identity.WebApi** | Core, Security, Database.BackOfficeIdentity, Database.ConsumerIdentity, BackOffice.Security, PublicSite.Security |
| **CmsBlazor.BackOffice.WebUI** | *(none — HTTP client only, §3.9)* |
| **CmsBlazor.PublicSite.WebUI** | *(none — HTTP client only, §3.9)* |
| **CmsBlazor.E2E.Tests** | BusinessCommands, BackOffice.Security — **for `FunctionTestFixture` only** (§9) |
| **CmsBlazor.BackOffice.WebUI.Tests** | BackOffice.WebUI |

**Naming convention for third-party integrations**: each one is its own project named `CmsBlazor.Integration.<Name>` (root namespace to match) — there is no single shared `CmsBlazor.Integration` project. `CmsBlazor.Integration.HangFireProvider` is the first; a future integration (e.g. a different queue, email provider, search index) gets its own `CmsBlazor.Integration.<Name>` sibling rather than a folder inside this one. Watch for the project's own root namespace colliding with a concrete class of the same simple name nested under it — this project's concrete implementation is `Services.HangFireService`, not `HangFireProvider`, specifically to avoid colliding with the project's own root namespace (`CmsBlazor.Integration.HangFireProvider`); pick a future integration's implementation class name with the same concern in mind.

```mermaid
graph TD
    Core[CmsBlazor.Core]
    DbCms[Database.Cms]
    DbBO[Database.BackOfficeIdentity]
    DbCons[Database.ConsumerIdentity]
    Sec[Security]
    BOSec[BackOffice.Security]
    PSSec[PublicSite.Security]
    Storage[Storage]
    Integration[Integration.HangFireProvider]
    DEQ[DataExecutionQueries]
    BC[BusinessCommands]
    BOApi[BackOffice.WebApi]
    PSApi[PublicSite.WebApi]
    IdApi[Identity.WebApi]
    BOUi[BackOffice.WebUI]
    PSUi[PublicSite.WebUI]

    DbCms --> Core
    DbBO --> Core
    DbCons --> Core
    Sec --> Core & DbBO & DbCons
    BOSec --> Core & DbBO & Sec
    PSSec --> Core & DbCons & Sec
    DEQ --> Core & DbCms & DbBO & DbCons & Sec
    BC --> DEQ & Storage & Integration
    BOApi --> BC & BOSec
    PSApi --> BC & PSSec
    IdApi --> Core & Sec & DbBO & DbCons & BOSec & PSSec

    BOUi -. HTTP .-> BOApi
    BOUi -. HTTP .-> IdApi
    PSUi -. HTTP .-> PSApi
    PSUi -. HTTP .-> IdApi
```

The dotted edges are **runtime HTTP calls, not project references** — that distinction is the
whole point of §3.9.

### 2.2 Key NuGet Dependencies

| Concern | Packages | Used in |
| --- | --- | --- |
| ORM | Microsoft.EntityFrameworkCore 10.0.*, Npgsql.EntityFrameworkCore.PostgreSQL 10.0.* | Core, Database.* |
| Identity | Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.* | Core, Database.* |
| CQRS | MediatR 14.1.0 | Core, BusinessCommands |
| Background jobs | Hangfire.Core 1.8.23, Hangfire.AspNetCore, Hangfire.PostgreSql 1.21.1 | Integration.HangFireProvider, BusinessCommands, WebApi |
| Spreadsheet parsing | ClosedXML 0.104.* | BusinessCommands (NDISSupportCatalogueImports — see §3.7) |
| Auth | Microsoft.AspNetCore.Authentication.JwtBearer 10.0.* | Security, WebApi |
| Serialization | Newtonsoft.Json 13.0.* | Core |
| API docs | Swashbuckle.AspNetCore 7.3.* (Core uses a `Microsoft.AspNetCore.App` FrameworkReference; the `Microsoft.AspNetCore.OpenApi` package is not used) | WebApi |
| JWT reading (UI) | System.IdentityModel.Tokens.Jwt 8.* — to *read*, not validate, this app's own just-issued tokens for display/claims | WebUI |
| Testing | xunit 2.*, Microsoft.NET.Test.Sdk 17.*, Testcontainers(.PostgreSql) 4.13.0, Npgsql 10.0.3, bunit 1.38.5 | tests/ |

Two transitive packages currently raise NuGet audit warnings on build (`dotnet build` reports
4 warnings, 0 errors): **Newtonsoft.Json 11.0.1** (high severity, GHSA-5crp-9r3c-p9vr — pulled in
via `Hangfire.Core` in `Integration.HangFireProvider`) and **AngleSharp 1.2.0** (moderate,
GHSA-pgww-w46g-26qg — via `bunit`). Note `Core` separately references Newtonsoft.Json **13.0.\***
directly; the vulnerable 11.0.1 is Hangfire's transitive pin, not a direct choice. See §8.

---

## 3. Layer-by-Layer Reference

### 3.1 CmsBlazor.Core (Foundation)

Zero project dependencies. Holds all abstractions shared across layers.

| Folder | Key types | Purpose |
| --- | --- | --- |
| `Abstracts/` | `BaseEntity`, `BaseDataExecution<TDbContext,TEntity>`, `BaseHandler<TItemResult,TResponse>`, `BasePaginatedHandler<,>`, `BaseCommandHandlerDataValidation<TCommand,TResponse>`, `BaseApiResponse<TResponse>`, `BaseResponse<,>`, `BasePaginatedResponse<,>`, `BaseItemResult<T>`, `BasePaginatedSearchCriteria<TSortField>`, `BaseIdentityContext<,>` | Generic base classes for entities, data execution, CQRS handlers, responses |
| `Interfaces/` | `IDataExecutable<TEntity>`, `IDbContext`, `IEntityIdentifier`, `IAuditable`, `ISoftDeletable`, `IChangedTrackable`, `IBaseIdentityContext` | Core contracts |
| `Attributes/` | `CommandDataValidationMethodAttribute(Order, methodName)` | Marks ordered validation methods |
| `Entities/` | `ChangedTrackingEntity` | Audit-trail record (EntityId, ChangeType, OldValues, NewValues) |
| `Enums/` | `SortDirection` | Shared enums |
| `Extensions/` | `DbContextExtensions` (`ApplySoftDeleteFilter`, `ApplyEnumToStringConversions`, `AuditEntity`), `ChangedTrackingExtensions`, `UserManagerExtensions` | Audit serialization, current-user resolution |
| `Commons/` | `PaginatedResult<T>` | Pagination envelope |

### 3.2 Database Layer (3 isolated projects)

Each owns exactly one `DbContext`, its entities, migrations, extensions, and a `ServiceCollectionExtension` DI registrar.

| Project | DbContext | Entities | DI extension |
| --- | --- | --- | --- |
| `Database.Cms` | `CmsDbContext : DbContext, IDbContext` | `PageEntity : BaseEntity, ISoftDeletable, IChangedTrackable`; enum `PageStatus`; `FileEntity : BaseEntity, ISoftDeletable, IChangedTrackable` (upload metadata only — `FileName`, `ContentType`, `SizeInBytes`, unique `BlobName`; bytes live in Azure Blob Storage, see §3.4); NDIS Support Catalogue reference data (§3.2.1), bulk-import tracking (§3.2.2), and consumer `Estimation` submissions (§3.2.3) | `AddCmsDbContext()` |
| `Database.BackOfficeIdentity` | `BackOfficeIdentityDbContext : IdentityDbContext<BackOfficeIdentityEntity>` | `BackOfficeIdentityEntity : IdentityUser<Guid>`, `BackOfficeRoleEntity : IdentityRole<Guid>` | `AddBackOfficeIdentityDbContext()` |
| `Database.ConsumerIdentity` | `ConsumerIdentityDbContext : IdentityDbContext<ConsumerIdentityEntity>` | `ConsumerIdentityEntity : IdentityUser<Guid>`, `ConsumerRoleEntity : IdentityRole<Guid>` | `AddConsumerIdentityDbContext()` |

**Physical table names drop the `Entity` suffix and are pluralized — across all three `Database.*`
projects.** Every entity declares an explicit `entity.ToTable("<Name>")` in its `DbContext`'s
`OnModelCreating`: `PageEntity` → `Pages`, `NDISSupportItemPriceEntity` → `NDISSupportItemPrices`,
`EstimationSupportItemPriceEntity` → `EstimationSupportItemPrices`, `ChangedTrackingEntity` →
`ChangedTrackings`. Pluralization is proper English, not a literal `+"s"` —
`NDISSupportCategoryEntity` → `NDISSupportCategories`, matching the `Partners`/`AspNetRoles` precedent
already in the solution. The C# class keeps its `*Entity` name (that convention is unchanged — see
copilot-instructions); only the database identifier changes. This is **not** automatic: the three
contexts declare essentially no `DbSet<T>` properties (they go through `Set<TEntity>()`), so EF's
default table name is the singular CLR type name, `Entity` suffix included. The one exception is
`ConsumerIdentityDbContext.ConsumerOtps` — `ConsumerOtpEntity` has no repository (§3.6.1), so its
consumer needs a `DbSet` to reach it. Omit the `ToTable(...)` call on
a new entity and it silently lands as `FooEntity`, inconsistent with every neighbour.

Two names were already compliant and are unchanged: the **ASP.NET Identity tables** keep their
framework-standard names (`AspNetUsers`, `AspNetRoles`, `AspNetUserClaims`, …) — the
claim/login/token/join tables aren't even project-defined entities, they come from framework types
like `IdentityUserClaim<Guid>` — and **`PartnerEntity` stays mapped to `Partners`**, which the
pluralization rule now makes consistent with everything else rather than an exception.

`ChangedTrackingEntity`'s mapping is the one applied centrally, inside `CmsBlazor.Core`'s shared
`AddChangedTracking()`. That extension is called by all three contexts, so editing it changes every
database at once: pointing it at `ChangedTrackings` required a matching migration in
`Database.Cms`, `Database.BackOfficeIdentity`, **and** `Database.ConsumerIdentity` — the identity
ones also picking up a pending `ChangeType` `varchar(50)` → `varchar(64)` widening left over from
when `AddChangedTracking` stopped hand-configuring that conversion. All three contexts are currently
drift-free (`dotnet ef migrations has-pending-model-changes` reports no pending changes for any of
them).

> **`Database.Cms`'s migration history was squashed to a single `InitialCreate` during this rename,
> and that was a forced correction, not housekeeping.** An earlier pass had renamed tables by
> hand-editing the migration files, which changed table-name strings but left constraint/index names
> (`PK_PageEntity`, `FK_NDISSupportItemEntity_…`, several truncated to 63 chars with a trailing `~`)
> untouched — and `ALTER TABLE … RENAME TO` doesn't rename constraints either. The history was
> therefore internally inconsistent: a subsequently *generated* migration emitted
> `DropForeignKey("FK_EstimationSupportItemPrice_Estimation_EstimationId")` against a database whose
> constraint was still named `FK_EstimationSupportItemPriceEntity_EstimationEntity_Estimatio~`, and
> failed with `42704 … does not exist` — reproducibly, even against a freshly created database,
> because the defect was in the migrations rather than the data. Regenerating the history from the
> model resolved it. The lesson is the one already in copilot-instructions: **don't hand-edit
> migrations.** Renames belong in a generated migration, where EF derives every dependent
> constraint/index name for you.

`CmsDbContext.OnModelCreating` applies a **global soft-delete query filter** for all `ISoftDeletable` entities and registers the `ChangedTracking` audit table. All three `DbContext`s also call `ApplyEnumToStringConversions()` **after** `AddChangedTracking()`, which walks every entity/property in the model (reflection-based, same pattern as the soft-delete filter) and converts any enum-typed property — present or future, in any of the three databases, including `ChangedTrackingEntity.ChangeType` (an `EntityState`) — to store the enum's member **name** (`EnumToStringConverter<TEnum>`, e.g. `"Draft"`) capped at `character varying(64)`, rather than its underlying `int`. No per-property `.HasConversion<string>()`/`.HasMaxLength(...)` calls are needed when adding a new enum property; it's automatic — `AddChangedTracking()` used to hand-configure `ChangeType`'s conversion itself (at `HasMaxLength(50)`) before this existed, and that manual config was removed once the automatic sweep superseded it, since leaving both would mean the manual one no longer did anything but still looked authoritative. `PageEntity.Status`, `NDISSupportItemEntity.CatalogueStatus`, `NDISSupportItemEntity.Unit`, `NDISSupportItemPriceEntity.Jurisdiction`, and `NDISSupportCatalogueImportEntity.Status` (§3.2.1, §3.2.2) are the current entity-specific examples — every one ships as a `character varying(64)` column in `Database.Cms`'s single squashed `InitialCreate` migration (`20260721185820_InitialCreate`), not as an `int`.

#### 3.2.1 NDIS Support Catalogue reference data (`Database.Cms/Entities`)

A 4-table reference dataset reconstructed from the NDIS Support Catalogue workbook — the source
spreadsheet is [tests/NDIS-Support-Catalogue-2024-25-v1.2.xlsx](tests/NDIS-Support-Catalogue-2024-25-v1.2.xlsx)
— each with a full CQRS/API layer in `CmsBlazor.BackOffice.WebApi` (§3.7, §3.8).

> **Dangling reference:** this document, the `ndis-catalogue` skill, and comments on three PublicSite controllers
> all cite an ER diagram at `NDIS-Support-Catalogue-2024-25-ER-diagram.mmd` in the repo root.
> **That file does not exist in this repository** (it may never have been committed, or was
> removed). Use the workbook above as the source of truth for the catalogue's shape; if the diagram
> is recovered, commit it at that path so the existing references resolve.

| Entity | Key attributes | Notes |
| --- | --- | --- |
| `NDISSupportCategoryEntity : BaseEntity, ISoftDeletable` | `SupportCategoryNumber` (int, unique) | 15 categories |
| `NDISRegistrationGroupEntity : BaseEntity, ISoftDeletable` | `RegistrationGroupNumber` (string, unique) | Independently assigned from category — most groups span several categories, so a support item's category can't be derived from its registration group |
| `NDISSupportItemEntity : BaseEntity, ISoftDeletable, IChangedTrackable` | `SupportItemNumber` (string, unique), `NDISRegistrationGroupId`/`NDISSupportCategoryId` (FK, `Restrict`), `CatalogueStatus` (enum `Current`/`Legacy`), `Unit` (enum `NDISSupportUnit`: `E`/`H`/`D`/`WK`/`MON`/`YR` — member names are the exact source-workbook codes) | The catalogue's Current and Legacy sheets share an identical shape with zero overlapping item numbers, so they're one entity with a status flag, not two |
| `NDISSupportItemPriceEntity : BaseEntity, ISoftDeletable` | `NDISSupportItemId` (FK, `Cascade`), `Jurisdiction` (enum, 10 values), unique on `(NDISSupportItemId, Jurisdiction)` | Normalizes the source catalogue's 10 wide per-state price columns into one row per jurisdiction; `PriceLimit` is null when the item requires a quote |

`NDISSupportItemEntity` is the only one of the four with `IChangedTrackable` — mirrors `PageEntity`'s
role as the primary editable/versioned entity; the three reference/child tables don't carry it. All
four CQRS features validate like every other: annotations on the `Create`/`Update` requests, and a
validation handler per command for uniqueness and references — `NDISSupportItems`' and
`NDISSupportItemPrices`' check that `NDISRegistrationGroupId`/`NDISSupportCategoryId` and `NDISSupportItemId`
reference an existing row before writing, since the DB-level FK constraint alone would surface as
an unhandled `DbUpdateException` rather than a clean `ValidationFailed` response. Deletes are soft
(`RemoveAsync`) — `NDISSupportCategoriesController`/`NDISRegistrationGroupsController` additionally block
deletion (`DeletionFailed`) while any `NDISSupportItemEntity` still references the row, since the FK is
`OnDelete(DeleteBehavior.Restrict)`; `NDISSupportItemsController`'s own delete does not check for
dependent prices, since a soft delete never triggers the DB's `Cascade` behavior on
`NDISSupportItemPriceEntity` anyway (that Cascade is real only for a hard delete, which no handler in
this feature performs).

#### 3.2.2 NDIS Support Catalogue bulk import (`NDISSupportCatalogueImportEntity`)

`NDISSupportCatalogueImportEntity : BaseEntity, ISoftDeletable` tracks one uploaded CSV/XLSX file
("Current Support Items" layout only) through async background processing into the four entities
above: `FileName`/`ContentType`/`BlobName` (upload metadata — bytes live in blob storage via
`IFileStorageService`, same convention as `FileEntity`), `Status` (enum `Pending`/`Processing`/
`Completed`/`Failed`), `TotalRowCount`/`SucceededRowCount`/`FailedRowCount`, `ErrorMessage`
(truncated summary of row-level failures or the exception message), `StartedAt`/`CompletedAt`. It
never holds parsed data itself — only upload metadata and outcome. See §3.7 for the CQRS feature
and background job that does the actual parsing/upserting, and §3.6/§8 for a background-job-specific
audit-stamping fix this feature required in `BaseUnitOfWork`.

#### 3.2.3 Consumer estimations (`EstimationEntity` + `EstimationSupportItemPriceEntity`)

A two-table header/line-item pair recording what a consumer selected out of the NDIS catalogue.
Written only by PublicSite's `Estimation` feature (§3.7, §3.8); nothing in BackOffice reads or
writes it yet.

| Entity | Key attributes | Notes |
| --- | --- | --- |
| `EstimationEntity : BaseEntity, ISoftDeletable` | `ConsumerId` (indexed), `ConsumerFullName`, `ConsumerEmail`, `IsFavourite` (`bool`); `ICollection<EstimationSupportItemPriceEntity> EstimationSupportItemPrices` | The header — one row per submitted batch |
| `EstimationSupportItemPriceEntity : BaseEntity, ISoftDeletable` | `EstimationId` (FK, `Cascade`), `LiveNDISSupportItemPriceId` (FK, `Restrict`), the price/item snapshot (`NDISSupportItemId`, `SupportItemNumber` `varchar(64)`, `Jurisdiction` enum, `PriceLimit` `numeric(10,2)` nullable), `Quantity` `numeric(10,2)`, `Subtotal` `numeric(12,2)` nullable | One row per selected price+quantity |

Four deliberate decisions here:

- **Consumer identity is denormalized onto the header, not a foreign key.** `ConsumerIdentityEntity`
  lives in a *different database* (`cms_consumer`), so Postgres/EF cannot enforce a cross-database
  FK — and without the copied columns `cms_blazor` would have no way to answer "who submitted this"
  at all. `ConsumerId` is indexed for per-consumer lookup. The values are captured from
  `IIdentityContext<ConsumerIdentityEntity>.CurrentUser` at write time.
- **Every price-descriptive value on a line is a point-in-time snapshot, not a live read.**
  `NDISSupportItemId`, `SupportItemNumber`, `Jurisdiction`, `PriceLimit`, and `Subtotal` are all frozen
  onto the line at submission time — a later catalogue re-import that renumbers an item or changes a
  price must not retroactively rewrite what a consumer already submitted. `LiveNDISSupportItemPriceId` is
  still kept as the FK/traceability link back to the source catalogue row, but the response is built
  from the snapshot columns, so the `LiveNDISSupportItemPrice`/`NDISSupportItem` navigations are never read to
  produce it. `PriceLimit`/`Subtotal` are nullable because a quotable item (`RequiresQuote`) has no
  fixed price. (Snapshotting the whole set, rather than only `Subtotal`, keeps the line internally
  consistent: a stored `Subtotal` alongside a *live* `PriceLimit` could otherwise disagree after a
  re-import.)
- **`IsFavourite` is a consumer-owned flag, toggled independently** via
  `UpdateEstimationFavouriteCommand` (§3.7/§3.8), defaulting to `false` on submission.
- **The two FKs have opposite delete behaviour on purpose.** `EstimationId` is `Cascade` (lines are
  owned by their header and meaningless without it); `LiveNDISSupportItemPriceId` is `Restrict` (catalogue
  reference data must not be removable out from under a submitted estimation). Note both are moot
  for the deletes this codebase actually performs, which are soft (§3.6).

### 3.3 Security Layer

**`CmsBlazor.Security`** (shared):

| Type | Purpose |
| --- | --- |
| `BaseTokenService<TUserIdentity, TJwtOptions>` | Full JWT lifecycle: `BuildClaimsAsync`, `GenerateAccessToken`, `GenerateRefreshToken` (64-byte RNG), `GetPrincipalFromExpiredToken` (validates `HmacSha256`), `HashToken` (SHA256) |
| `BaseJwtOptions` | `SecretKey`, `Issuer`, `Audience`, `AccessTokenExpirationMinutes` (default 120) |
| `ITokenService<TUserIdentity>`, `IIdentityContext<TUserIdentity>` | Contracts |
| `BaseCmsAuthorizeAttribute` | Abstract authorization attribute (`Attribute, IAsyncAuthorizationFilter`) that requires an authenticated user, pins the token's `iss`/`aud` to the domain `JwtOptions` (resolved from request services), optionally enforces roles, and honors `[AllowAnonymous]` |
| `PartnerJwtOptions` | RS256 partner-token config: `Issuer`, `Audience`, `AccessTokenExpirationMinutes`, `PrivateKeyPepper` (server-held secret, config/env only — never stored in the `Partners` table; see §5 key-wrapping) — no shared keypair, each partner has its own keys |
| `IPartnerTokenService` / `PartnerTokenService` | RS256 partner (machine-to-machine) tokens signed/validated with **per-partner** keys: `GenerateAccessToken(partner, out expiresAt)` (decrypts the partner's `EncryptedPrivateKeyPem` using a passphrase derived from the stored `SecretHash` **and** `PrivateKeyPepper` — see `DerivePemPassphrase` — and signs), `ValidateAccessTokenAsync(token, partner)` (verifies against the partner's `PublicKeyPem`, pins `RsaSha256`), `GetUnvalidatedPartnerId` (reads `sub` to resolve the partner), `GeneratePartnerKeyPair(partnerId, partnerSecret)` (provisioning/rotation: keypair + `SecretHash` + a genuine RSA-SHA256 `PartnerSignature` over `"{PartnerId}:{SecretHash}"`, signed with the freshly-generated private key; the private key is wrapped with the pepper-derived passphrase, not `SecretHash` directly), `VerifyPartnerCredentials(partner, partnerSignature, publicKeyPem)` (header `PublicKeyPem` vs stored, DER-normalized; submitted `PartnerSignature` vs stored, constant-time; then `RSA.VerifyData` of `PartnerSignature` over `"{PartnerId}:{SecretHash}"` against `PublicKeyPem` — all three required, no private-key access), `HashSecret` (SHA256) |
| `CmsPartnerAuthorizeAttribute` | `Attribute, IAsyncAuthorizationFilter` gating an endpoint by scope; validates the RS256 partner token (from `X-Partner-Token`/`Authorization`) and requires the scope be both granted (token `scope` claim) and requested (`X-Scope` header) |
| `CmsExceptionFilterAttribute` | Global exception filter → structured `ExceptionResponse` (HTTP 520) |
| `AddJwtAuthentication(params BaseJwtOptions[])` / `AddPartnerSecurityServices(PartnerJwtOptions)` | Multi-issuer JWT bearer config; partner RS256 token service registration |

**Domain Security projects** each provide a concrete `TokenService`, sealed `JwtOptions : BaseJwtOptions`, a sealed `*IdentityContext` (resolves current user from `HttpContext`), a roles enum, an `Add*SecurityServices(JwtOptions)` extension that wires Identity + token service, and a sealed combined `Cms*AuthorizeAttribute : BaseCmsAuthorizeAttribute` (in `Middlewares/`) taking the domain role enum.

| Domain | Identity context | Combined authorize attribute | Roles |
| --- | --- | --- | --- |
| BackOffice | `BackOfficeIdentityContext` | `CmsBackOfficeAuthorizeAttribute` | `Admin`, `Editor`, `Author`, `Contributor`, `Subscriber` |
| PublicSite | `ConsumerIdentityContext` | `CmsPublicSiteAuthorizeAttribute` | `NDISParticipant`, `NDISProvider`, `NDISSupportCoordinator` |

**Authentication, issuer/audience pinning, and role authorization are enforced by one attribute.** `BaseTokenService.BuildClaimsAsync` emits one `ClaimTypes.Role` claim per role, and each domain's `Cms*AuthorizeAttribute` takes its role enum, e.g. `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]`. With no roles it is auth + issuer/audience only; with roles it additionally requires membership in at least one listed role. It is applied **per controller/action** (no global filter); role records must be seeded/assigned per identity database.

**Partner (machine-to-machine) auth** is a separate layer, independent of the symmetric user tokens. Partners are rows in the `Partners` table (`cms_backoffice`): `PartnerId` (unique), `PartnerSignature` (unique — the credential), `SecretHash` (SHA256, server-side only), `PublicKeyPem`, `EncryptedPrivateKeyPem`, `Name`, `Scopes` (space-delimited), `IsActive`. At provisioning (`GeneratePartnerKeyPair`) the server generates a per-partner RSA keypair, derives `SecretHash = SHA256(secret)`, encrypts the private key with a passphrase derived from `SecretHash` **and** the server-held `PrivateKeyPepper` (config, not in the DB — see §5), and produces `PartnerSignature` — a genuine RSA-SHA256 signature (PKCS#1 v1.5) over `"{PartnerId}:{SecretHash}"`, produced with the freshly-generated private key — issuing `PartnerId` + `PartnerSignature` to the partner **once**; the partner stores both and replays them unchanged on every call to `POST /api/partner/token`, sending its public key in the `X-Partner-Public-Key` header (no per-request signing or timestamp). `VerifyPartnerCredentials` requires three checks to pass: the header public key equals the stored `PublicKeyPem` (DER-normalized), the submitted `PartnerSignature` equals the stored value (constant-time), and `RSA.VerifyData` of `PartnerSignature` over `"{PartnerId}:{SecretHash}"` succeeds against `PublicKeyPem` (proving it was produced by the matching private key, without the server ever touching that private key, and detecting a tampered `SecretHash`/`PublicKeyPem` as a side effect). On success the server issues an **RS256 JWT signed with that partner's private key** (decrypted from `EncryptedPrivateKeyPem` using the pepper-derived passphrase) carrying the `scope` claim; the partner then calls a gated endpoint with `X-Partner-Token` + `X-Scope`, validated against that partner's `PublicKeyPem`. `[CmsPartnerAuthorize("scope")]` enforces that the scope is both granted by the token and requested via the header. The `PartnerJwt` config section holds `Issuer`/`Audience`/expiration/`PrivateKeyPepper`.

**Partner lifecycle (admin)** lives in **`CmsBlazor.BackOffice.WebApi`'s `PartnersController`** (`api/partners/v1`, class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`) — a separate controller/API from `PartnerAuthController`'s `IssueToken` (`CmsBlazor.Identity.WebApi`, anonymous, talks to `BackOfficeIdentityDbContext` directly like the other Identity auth controllers). `PartnersController` itself is a full CQRS feature under `CmsBlazor.BusinessCommands.BackOffice.Partners`, structured like `Users` (§3.7): `GetPartnersQuery` (paginated list via `SearchCriteriaPartnerRequest`/`PartnerSortByField`), `GetPartnerByPartnerIdQuery`, `CreatePartnerCommand`, `UpdatePartnerCommand` (Name/Scopes only), `DeletePartnerCommand` (soft delete via `RemoveAsync`), plus domain-specific `RotatePartnerSecretCommand`/`SetPartnerStatusCommand` — all addressed by the external `PartnerId` string, not the internal `Guid Id` (unlike `Users`' Guid-keyed routes). Data access goes through `IBackOfficeUnitOfWork<BackOfficeIdentityEntity>.PartnerRepository` (`IPartnerRepository<TUserIdentity> : IBaseRepository<PartnerEntity, IPartnerExecution, TUserIdentity>`, backed by `PartnerExecution : BaseDataExecution<BackOfficeIdentityDbContext, PartnerEntity>`) — the controller itself only calls `IMediator.Send(...).ToActionResult()`. `PartnerEntity` implements `IAuditable`, so `BaseUnitOfWork.SaveChangesAsync` stamps `CreatedDate`/`ModifiedDate`/`CreatedBy`/`ModifiedBy` automatically.

Responses are deliberately split in two, not merged into one shape: `PartnerResponse`/`PartnerItemResult` (List/Get/Update/Status/Delete) excludes `PartnerSignature` — it's a bearer credential, not a display field, and returning it on every read would leak every partner's live credential (mirrors `UserItemResult` excluding `PasswordHash`). Only `PartnerCredentialResponse`/`PartnerCredentialItemResult` (Create/Rotate — `BaseHandler<PartnerCredentialItemResult, PartnerCredentialResponse>`) carries `PartnerSignature`, as the one-time reveal; `PartnerTransformationExtensions` exposes `ToItemResult()`/`ToItemResultQueryable()` (safe) and `ToCredentialItemResult()` (secret-bearing) separately so this can't be conflated by accident.

`POST /api/partners/v1` provisions a new partner (calls `IPartnerTokenService.GeneratePartnerKeyPair`, persists the row, returns `PartnerSignature` + `PublicKeyPem` — the only time the signature is retrievable); `POST /api/partners/v1/{partnerId}/rotate` regenerates the keypair/signature for an existing partner, immediately invalidating the previous `PartnerSignature` (it can no longer verify against the new `PublicKeyPem` or match the new stored value) — the primary mitigation for a leaked/captured credential, since it has no natural expiry; `POST /api/partners/v1/{partnerId}/status` toggles `IsActive`. Deactivation is total and immediate: `CmsPartnerAuthorizeAttribute` reloads the partner and re-checks `IsActive` on every request, so it revokes already-issued access tokens too, not just future `/token` calls. `DELETE /api/partners/v1/{partnerId}` soft-deletes (global soft-delete filter drops it from every query, including `IssueToken`'s lookup) — prefer status deactivation for a reversible block, delete for permanent removal. Both `Identity.WebApi` and `BackOffice.WebApi` register `IPartnerTokenService` (`AddPartnerSecurityServices`) and **must share the identical `PartnerJwt:PrivateKeyPepper` value** — a partner provisioned/rotated via `BackOffice.WebApi` has its private key wrapped with that host's pepper, and `Identity.WebApi`'s `IssueToken` must derive the same passphrase to decrypt it. `PartnerAuthController` keeps its class-level `[AllowAnonymous]` since `IssueToken` is its only action; `PartnersController` never carries one, since — per `BaseCmsAuthorizeAttribute.AllowsAnonymous` inspecting aggregated endpoint metadata — a class-level `[AllowAnonymous]` would silently bypass `[CmsBackOfficeAuthorize]` on every action in that controller.

### 3.4 CmsBlazor.Storage (Blob Storage Abstraction)

A leaf project (no project references) that isolates the file-bytes storage backend behind an
interface, so `BusinessCommands` never talks to a specific cloud SDK directly.

| Type | Purpose |
| --- | --- |
| `IFileStorageService` | `UploadAsync(blobName, content, contentType)`, `DownloadAsync(blobName)` (returns `null` if the blob doesn't exist), `DeleteAsync(blobName)` (idempotent) |
| `AzureBlobFileStorageService` | Implements `IFileStorageService` via `Azure.Storage.Blobs`' `BlobContainerClient`; `DownloadAsync` fully buffers the blob into a `MemoryStream` before returning, to avoid the SDK stream's lifetime being tied to the response past the MediatR handler→controller boundary |
| `StorageOptions` (abstract) | `StorageProvider`, `MaxSizeBytes` (default 25 MB) — common base for every storage backend's options |
| `AzureBlobStorageOptions : StorageOptions` | Adds `ConnectionString`, `ContainerName` — the `FileStorage` config section |
| `AddAzureBlobFileStorage(AzureBlobStorageOptions)` | Registers the concrete `AzureBlobStorageOptions`, **the same instance again against the abstract `StorageOptions`**, and `IFileStorageService` — all singletons |
| `LocalFileSystemStorageService` | Local-disk alternative implementing the same `IFileStorageService` contract, rooted at `FileSystemStorageOptions.RootPath`; rejects any `blobName` that resolves outside the root (absolute paths, `../` traversal) since a filesystem path is more exploitable than an opaque blob-store key; `DownloadAsync` buffers into a `MemoryStream` the same way, for the same handler→controller lifetime reason |
| `FileSystemStorageOptions : StorageOptions` | Adds `RootPath` |
| `AddLocalFileSystemStorage(FileSystemStorageOptions)` | Same dual registration (`FileSystemStorageOptions` + `StorageOptions` + `IFileStorageService`). **Which backend is active is chosen by config, not by editing code**: `Program.cs` branches on `FileStorage:StorageProvider` (`"AzureBlob"` → `AddAzureBlobFileStorage`, `"FileSystem"` → `AddLocalFileSystemStorage`), binding the same `FileStorage` section to that provider's options type. Exactly one is registered; note the branch has no `else`, so an unrecognized/missing `StorageProvider` value registers **no** `IFileStorageService` and every file endpoint fails at DI resolution |

**Consumers that only need provider-neutral settings must depend on the abstract `StorageOptions`,
not a concrete provider's options type.** `MaxSizeBytes` (and `StorageProvider`) live on the base
precisely so a caller doesn't have to know which backend is active — and since exactly one provider
is registered per host, injecting `AzureBlobStorageOptions` directly makes that consumer
un-resolvable the moment config selects `FileSystem`. `UploadFileCommandHandler` takes
`StorageOptions` for this reason; it only ever reads `MaxSizeBytes`. (This was a real startup
failure, not a hypothetical: the handler previously took `AzureBlobStorageOptions`, so
`BackOffice.WebApi` could not build its service provider at all under
`appsettings.Development.json`, which selects `"FileSystem"`.) Only a provider's own implementation
class — `AzureBlobFileStorageService`, `LocalFileSystemStorageService` — should inject the concrete
options type, since those genuinely need `ConnectionString`/`ContainerName`/`RootPath`.

`CmsBlazor.BusinessCommands.BackOffice.Files`' `UploadFileCommandHandler` uploads the blob **before**
opening the DB transaction (an orphaned blob with no metadata row is recoverable/ignorable; a
metadata row pointing at a blob that failed to upload is not) — see §3.7. `BlobName` is always a
generated `{Guid}{extension}`, never derived from the caller-supplied file name, so it's safe to use
directly as an object key. `appsettings.Development.json` selects the `FileSystem` provider for
local dev; the base `appsettings.json` selects `AzureBlob` and currently carries a **real** Azure
Storage account key, which is a live secret sitting in a committed-by-convention file (see §8).

### 3.5 CmsBlazor.Integration.HangFireProvider (Third-Party Integration)

A leaf project (no project references), mirroring `CmsBlazor.Storage`'s role but for the Hangfire
package: isolates its static/global API (`JobStorage.Current`, `IMonitoringApi`) and its DI-registered
`IBackgroundJobClient`/`IRecurringJobManager` behind one interface, so `BusinessCommands` depends on
that interface rather than the Hangfire package's types directly. It's the first of the
`CmsBlazor.Integration.<Name>` family (§2.1) — one project per third-party integration, not a shared
`CmsBlazor.Integration` project.

| Type | Purpose |
| --- | --- |
| `IHangFireService` | `GetOverview()`, `GetRecurringJobs()`, `GetJobs(state, from, count)`, `TriggerRecurringJob`/`RemoveRecurringJob`/`RequeueJob`/`DeleteJob(id)` — all four `false` if the id doesn't exist |
| `Services.HangFireService` | Implements it: `GetOverview()` maps `IMonitoringApi.GetStatistics()`; `GetRecurringJobs()` reads `JobStorage.Current.GetConnection().GetRecurringJobs()`; `GetJobs()` normalizes the six per-state Hangfire DTOs (`EnqueuedJobDto`/`ScheduledJobDto`/.../`DeletedJobDto`) into one `HangFireJobResult` shape — **`Enqueued` reads the `"default"` queue only**, which was written when this codebase used no named queues and is now a real blind spot: `EstimationExportProcessor` runs on the `"estimation-export"` queue (§3.5.1), so a pending export is invisible to `GET /api/hangfire/v1/jobs?state=Enqueued` (once it starts or finishes it reappears, since the Processing/Succeeded/Failed DTOs aren't queue-scoped). Fix by enumerating `IMonitoringApi.Queues()` rather than hardcoding `"default"`; trigger/remove check `GetRecurringJobs([id])` first, while requeue/delete rely on `BackgroundJobClientExtensions.Requeue`/`Delete` already returning `false` when the job id doesn't exist. Named `HangFireService`, not `HangFireProvider`, specifically to avoid colliding with the project's own root namespace (`CmsBlazor.Integration.HangFireProvider`) |
| `HangFireOverviewResult`, `RecurringJobResult`, `HangFireJobResult`, `HangFireJobState` (enum) | Plain DTOs — deliberately not `BaseItemResult<T>` (see §3.7) |
| `AddHangFireProvider()` | Registers `IHangFireService` as scoped — call after `AddHangfire(...)`/`AddHangfireServer()` in `Program.cs`, since `HangFireService` depends on the `IBackgroundJobClient`/`IRecurringJobManager` those register |

A `Job`'s `Type`/`Method` can fail to resolve if the underlying class was renamed/removed after the
job was scheduled (Hangfire sets `LoadException` and leaves `Job` null in that case) — every DTO→result
mapping in `HangFireService` checks `LoadException == null` before calling `Job.ToString()`, falling
back to a null `MethodName` rather than throwing.

#### 3.5.1 The other three integrations (PuppeteerPdf, SignalR, Smtp)

All three follow `HangFireProvider`'s shape — a leaf project, one interface, an `Add*` DI
extension — and exist so `BusinessCommands` can depend on a capability without depending on a
vendor SDK or on a WebApi host.

| Project | Interface | Implementation notes |
| --- | --- | --- |
| `PuppeteerPdf` | `IHtmlToPdfRenderer.RenderAsync(html)` | `PuppeteerHtmlToPdfRenderer` is a **singleton** — launching Chromium costs hundreds of ms to seconds, so one browser process is kept for the app lifetime and a `Page` is opened per render. Launch is **lazy** (first render, not startup, so it never blocks a container health check) behind a `SemaphoreSlim` so concurrent first calls don't race. With `ExecutablePath` empty it downloads a bundled Chromium into the OS temp dir — deliberately *not* `BrowserFetcher`'s default `[appdir]/.local-chromium`, which is root-owned in the Docker image while the app runs as non-root. |
| `SignalR` | `IEstimationExportNotifier.NotifyExportStatusChangedAsync(consumerId, message)` | `EstimationExportHub` is `[Authorize]`, mapped at `/hubs/estimation-export`. Pure push — the client never invokes a hub method. `OnConnectedAsync` puts each connection in a group named from its **own** `sub`/`NameIdentifier` claim, so a connection can't subscribe to another consumer's exports. The payload uses plain strings, not `Database.Cms` enums, to keep the project a true leaf. |
| `Smtp` | `IEmailSender.SendAsync(to, subject, htmlBody)` | MailKit. `Username` empty ⇒ skip `AuthenticateAsync`, `EnableSsl` false ⇒ `SecureSocketOptions.None`, both so a dev SMTP catcher (Mailpit, §10) works unauthenticated. |

**Hangfire now runs on two hosts, split by named queue**, and that split is load-bearing rather
than cosmetic. Both servers share the same `cms_blazor` job storage:

| Host | `AddHangfireServer` | Queue | Owns |
| --- | --- | --- | --- |
| `BackOffice.WebApi` | unconfigured | `"default"` | `NDISSupportCatalogueImportProcessor` |
| `PublicSite.WebApi` | `o.Queues = ["estimation-export"]` | `"estimation-export"` | `EstimationExportProcessor` (`[Queue("estimation-export")]`) |

Without it, either server could dequeue the other's job type and fail to resolve its constructor
dependencies from DI — `EstimationExportProcessor` needs `ICmsUnitOfWork<ConsumerIdentityEntity>`,
which BackOffice never registers, and the reverse holds for the import processor on PublicSite. A
new job class must carry a `[Queue]` matching the host that registers it. (§3.5 notes the
management API's `Enqueued` view still only reads `"default"`.)

### 3.6 CmsBlazor.DataExecutionQueries (Data Access)

Generic over `TUserIdentity : IdentityUser<Guid>` to serve both surfaces.

```
IDataExecutable<TEntity>                    ← CRUD contract (Core)
   └ BaseDataExecution<TDbContext,TEntity>  ← base impl (Core)
        └ PageExecution : IPageExecution    ← per-entity execution

IBaseRepository<TEntity,TDataExecution,TUserIdentity>   ← TDataExecution = the INTERFACE (IPageExecution)
   └ BaseRepository<,,>                      ← creates TDataExecution via ActivatorUtilities; depends on IDbContext
        └ BackOffices/PageRepository, PublicSites/PageRepository (sealed)
                                             ← TDataExecution = the CONCRETE class (PageExecution)

ICmsUnitOfWork<TUserIdentity> / IBackOfficeUnitOfWork<T> / IConsumerUnitOfWork<T>
   └ BaseUnitOfWork<TDbContext,TUserIdentity> ← SaveChangesAsync (auto-audit), ExecuteInTransactionAsync
        └ CmsUnitOfWork (sealed)              ← exposes typed repositories
```

- **`BaseRepository` binds `TDataExecution` to the concrete `*Execution` class, while `I*Repository` binds it to the `I*Execution` interface.** That asymmetry is intentional and load-bearing: `BaseRepository`'s constructor calls `ActivatorUtilities.CreateInstance<TDataExecution>(...)`, which cannot instantiate an interface — so `PageRepository : BaseRepository<PageEntity, PageExecution, …>` must name the class. It compiles cleanly *only* because `IBaseRepository<TEntity,TDataExecution,TUserIdentity>` never mentions `TDataExecution` in a member signature (it's effectively a phantom type parameter there), so `IPageRepository : IBaseRepository<PageEntity, IPageExecution, …>` can bind the interface without conflict. Don't "fix" the inconsistency by switching the concrete repository to the interface — that throws `Instances of abstract classes cannot be created` at first use.
- **Soft vs hard delete**: `RemoveAsync` sets `IsDeleted/DeletedAt/DeletedBy` (Modified state); `DeleteAsync` physically removes.
- **Auto-audit**: `SaveChangesAsync` stamps `CreatedDate/ModifiedDate/CreatedBy/ModifiedBy` on `IAuditable` entries — every `BaseEntity` is `IAuditable` transitively (`BaseEntity : IEntityIdentifier`, and `IEntityIdentifier : IAuditable`), so this applies to all entities, not just ones that declare it explicitly.
- **Changed-tracking**: `AddAsync/RemoveAsync(allowChangedTracking: true)` writes a `ChangedTrackingEntity` snapshot.
- **DI**: `AddPostgresDataExecutionQueries<TIdentityUser>()` registers BackOffice or PublicSite repositories depending on the identity type.
- **The paginated sort path has two reflection/expression traps that are easy to reintroduce.** Every `Get*sQuery` handler routes through `BasePaginatedSearchCriteria.GetSortFieldInfoBy(...)` → `QueryExtensions.ApplyOrderBy(...)`, and both sides had a defect that broke *every* paginated list endpoint at runtime while compiling perfectly. (a) `GetEntityPropertyInfo<TEntity>` must fall back to scanning `type.GetInterfaces()`: `Type.GetProperty` on an **interface** type does not search interfaces it extends, so resolving the default sort fields `CreatedDate`/`ModifiedDate` off `IEntityIdentifier` fails — they're declared on the `IAuditable` it extends. (b) `ApplyOrderBy` must build `Expression.Convert(property, typeof(object))`, **not** `Expression.Convert(property, sortField.PropertyType)` — the latter is a same-type no-op for value types, and `Expression.Lambda<Func<TEntity, object>>` then throws because a `DateTime`/`int`/`bool`/enum body was never boxed to `object`. Nearly every sortable column in this codebase is a value type, so getting this wrong fails on the default sort, not some edge case.
- **Audit stamping tolerates "no current user" — required for background jobs.** `SaveChangesAsync` resolves the acting user via a private `TryGetCurrentUser()` that catches the `InvalidOperationException` `IIdentityContext<T>.CurrentUser` throws when there's no `HttpContext` at all (a Hangfire job, not a web request), treating it as "no user" (`null`) rather than letting it propagate — `DbContextExtensions.AuditEntity` already accepts a null user and simply leaves `CreatedBy`/`ModifiedBy` null. Before this, ANY `SaveChangesAsync` touching an `IAuditable` entity (i.e. any entity) from inside a background job would crash immediately, since `BackOfficeIdentityContext.GetCurrentUser()` → `UserManagerExtensions.GetCurrentUserAsync` throws precisely when `httpContextAccessor.HttpContext == null`. This was a latent, previously-unexercised gap — no background job had ever actually persisted an `IAuditable` entity before `NDISSupportCatalogueImportProcessor` (§3.7/§3.2.2). The fix only changes behavior for the "no `HttpContext` at all" case; genuine HTTP-context resolution is untouched.

#### 3.6.1 Entity ↔ repository is 1:1 (with three structural exceptions)

Every entity is reached through **exactly one** repository, and every repository serves **exactly
one** entity: `FooEntity` → `IFooExecution`/`FooExecution` → `IFooRepository` → `FooRepository`,
surfaced as a property on a unit of work. 15 of the 18 entities are wired this way.

The one-entity half is structurally enforced and currently has **zero** violations —
`BaseRepository<TEntity, TDataExecution, TUserIdentity>` is generic over a single entity, and all
`I*Repository` interfaces are bare `: IBaseRepository<…>` with, at the time of writing, exactly
one extra member across the whole layer. Work spanning two entities composes two repositories off
the unit of work (`AssignRoleCommandHandler` uses `BackOfficeRoleRepository` **and**
`BackOfficeUserRepository`) rather than growing a join method on either.

That one member — `IConsumerRepository.GenerateNextConsumerClientIdAsync()` — sets the bar for
when another is justified: it wraps a sequence generator that otherwise requires the raw
`DbContext`, and it exists precisely because the units of work stopped exposing `Context`. Add a
member to keep a handler off the `DbContext`; never to spare a handler from writing its own
`Where`.

Three entities have no repository, each for a **layering** reason rather than a stylistic one —
their only consumer sits below `DataExecutionQueries` in the legal reference flow, so a repository
would be unusable by the code that needs it:

| Entity | Reached by | Why no repository |
| --- | --- | --- |
| `ChangedTrackingEntity` | `ChangedTrackingExtensions` (`CmsBlazor.Core`) | `Core` is the bottom layer and references nothing |
| `ConsumerOtpEntity` | `ConsumerPasswordResetService` + `ConsumerRegistrationVerificationService` (`PublicSite.Security`) | `*.Security` sits *below* `DataExecutionQueries`; also the one entity with an explicit `DbSet<>` |

`ConsumerRoleEntity` was a third exception until recently — ASP.NET Identity's `RoleManager` was
the only thing touching it. Once `BusinessCommands` needed to query consumer roles it gained
`IConsumerRoleRepository` on `IConsumerUnitOfWork`, mirroring `IBackOfficeRoleRepository` (which
`AssignRoleCommandHandler`/`RemoveRoleCommandHandler`/`CreateUserCommandHandler` use to resolve
roles by name). The lesson generalises: a framework-managed entity is exempt only for as long as
nothing in `BusinessCommands` reads it — at that point wire the repository rather than reaching
for `RoleManager` from a handler.

Two repositories are deliberately named after their *role* rather than their entity —
`BackOfficeIdentityEntity` → `IBackOfficeUserRepository` and `ConsumerIdentityEntity` →
`IConsumerRepository`. A census that greps for `I<EntityName>Repository` reports both as missing;
they are not.

Repositories are paired `BackOffices/` + `PublicSites/` for every entity both surfaces read;
`BackOfficeUser`, `BackOfficeRole` and `Partner` (all `cms_backoffice`) have a `BackOffices/`
implementation only, since the consumer surface has no business reading admin identity data.

### 3.7 CmsBlazor.BusinessCommands (CQRS)

Split into `BackOffice/` and `PublicSite/`, each free to expose full CRUD. BackOffice currently has `Pages/`, `Users/`, `Consumers/` (all full CRUD), `Partners/` (full CRUD — list/get/create/update/delete plus domain-specific rotate/status; the entity is constructed inline in the handler rather than via a `Models/Requests/Transformations/ToEntity`, so there's no `Transformations/` folder here), `Files/` (full CRUD plus a download query — see below), `HangFireJobs/` (no entity/repository at all — see below), the NDIS Support Catalogue's four full-CRUD features — `NDISSupportCategories/`, `NDISRegistrationGroups/`, `NDISSupportItems/`, `NDISSupportItemPrices/` (§3.2.1) — each mirroring `Partners`' lightweight static-validation style rather than `Pages`' reflection-based one, and `NDISSupportCatalogueImports/` (upload + status query, plus a `BackgroundJobs/` processor — see below); PublicSite has `Pages/`, `NDISSupportCategories/`, `NDISSupportItems/`, and `NDISSupportItemPrices/` (all query-only — no `CommandHandlers/`) plus `Estimations/` (the first PublicSite **write** feature — `StoreEstimationCommand` and `UpdateEstimationFavouriteCommand`, alongside one consumer-scoped paginated read, `GetMyEstimationsQuery`; see below and §3.8). Each feature folder (e.g., `Pages/`) contains:

```
CommandHandlers/     *CommandHandler : BaseHandler<TItemResult,TResponse>, IRequestHandler<TCommand,TResponse>
QueryHandlers/       *QueryHandler  : BaseHandler / BasePaginatedHandler (every list), IRequestHandler<TQuery,TResponse>
Interfaces/Commands/  record *Command(...) : IRequest<TResponse>
Interfaces/Queries/   record *Query(...)   : IRequest<TResponse>
Models/Requests/      *Request + Transformations/ (ToEntity)
Models/Responses/     sealed *Response, *PaginatedResponse + DTOs/ (*ItemResult, transformations)
Models/Enums/         *SortByField, *CommandHandlerErrorCodes, *QueryHandlerErrorCodes
Validations/          Commands|Queries/<Request>ValidationHandler : BaseCommandHandlerDataValidation (+ shared rules, e.g. TransactionStatusTransitions)
BackgroundJobs/       Hangfire job classes
```

**Every error is a standard ValidationProblemDetails** `{type, title, status, errors, traceId}` in both CQRS hosts — `Core/Filters/ValidationProblemResultFilter`, an always-run result filter registered by `MvcBuilderExtensions.AddValidationProblemErrors()` and ordered before ASP.NET's `ClientErrorResultFilter`, so it also sees authorization and exception short-circuits. A failed `BaseApiResponse` becomes `errors: { "<ErrorCode>": [message] }` with the message as `title`, at the status its `ToActionResult()` chose; the exception filter's result the same way (`InternalError`, 520 — its exception details no longer reach the client); a bare status (`Cms*Authorize`'s 401/403, `NotFound()`) is keyed by the status name. It's built with ASP.NET's `ProblemDetailsFactory`, like an annotation failure, so `type` and `traceId` match. Success keeps the `{data, success, message}` envelope.

**Validation is two layers, and never in a handler.** A request's shape is annotations on its model or action parameter — DataAnnotations plus `CmsBlazor.Core.Attributes.Validations` (`RequiredText`, `Code`, `RequiredId`, `PositiveWholeNumber`, `UploadedFile`, …), `IValidatableObject` for cross-field rules — which `[ApiController]` rejects with ASP.NET's own ValidationProblemDetails (400, `errors` keyed by field). Anything that reads data (exists, unique, owned, status, on sale) is the request's `<Command or Query>ValidationHandler`. The handler is left with the work and its concurrency guards (conditional updates, unique-index catches, atomic holds), loading what was validated with `FirstAsync`.

**Validation dispatch** is a MediatR pipeline behaviour: `CommandDataValidationBehavior<TRequest,TResponse>` (`Core/Behaviors`, added with `AddOpenBehavior` in both CQRS hosts) finds the request's `BaseCommandHandlerDataValidation<TRequest,TResponse>` subclass in the request's assembly (cached per request type; more than one throws), creates it via `ActivatorUtilities` with the request, and runs its methods marked `[CommandDataValidationMethod(order, name)]` in order — the first failing response (`IApiResponse.Success == false`) is returned and the handler never runs.

**`Files/` breaks the `BaseResponse` convention on purpose for downloads.** `UploadFileCommand`/`DeleteFileCommand`/`GetFilesQuery`/`GetFileByIdQuery` all follow the standard `BaseHandler`/`BaseResponse`/`ItemResult` shape (`FileItemResult` carries `FileName`/`ContentType`/`SizeInBytes`/`DownloadUrl`, the last built by `FileTransformationExtensions`). `GetFileDownloadQuery`, however, returns raw file bytes for the controller to stream — a JSON envelope doesn't fit that — so its handler (`GetFileDownloadQueryHandler`) does **not** inherit `BaseHandler` and its result type, `FileDownloadResult` (`Content: Stream`, `ContentType`, `FileName`), is a plain class, not a `BaseResponse`. It's still dispatched through `IMediator.Send(...)` like every other request, just not converted via `.ToActionResult()` — `FilesController.DownloadFile` calls `File(result.Content, result.ContentType, result.FileName)` directly, returning `404` when the handler returns `null` (metadata row missing, or present but its blob is missing from storage — see §3.4). `UploadFileCommandHandler` uploads the blob via `IFileStorageService` **before** persisting the `FileEntity` row inside `_unitOfWork.ExecuteInTransactionAsync` — if the blob upload fails, nothing is written to Postgres; if the DB write fails after a successful upload, the result is an orphaned blob with no metadata row, judged the safer failure mode over a metadata row with no backing blob. `DeleteFileCommand` soft-deletes only (`RemoveAsync`, mirrors every other `Delete*Command` in this codebase) and deliberately does **not** purge the blob — there's no hard-delete path for files yet.

**`HangFireJobs/` is the first feature with no entity, repository, or unit of work at all** — it manages Hangfire's own job storage (see §3.5), not a `CmsDbContext` table, so there's nothing for `IDataExecutable`/`IBaseRepository` to wrap. Its six handlers (`GetHangFireOverviewQueryHandler`, `GetRecurringJobsQueryHandler`, `GetHangFireJobsQueryHandler`, `TriggerRecurringJobCommandHandler`, `RemoveRecurringJobCommandHandler`, `RequeueJobCommandHandler`, `DeleteJobCommandHandler`) are plain `IRequestHandler<TRequest,TResponse>` implementations injecting `IHangFireService` directly — none inherit `BaseHandler<TItemResult,TResponse>`, because that base's `TItemResult : BaseItemResult<TItemResult>` constraint requires a `Guid Id` plus `CreatedDate`/`ModifiedDate`, which doesn't fit Hangfire's own DTOs (string job ids, state-specific timestamps, no audit trail — the same mismatch `FileDownloadResult` sidesteps for a different reason above). Its four response classes (`HangFireOverviewResponse`, `RecurringJobsResponse`, `HangFireJobsResponse`, `HangFireActionResponse`) derive directly from `BaseApiResponse<TSelf>` instead of `BaseResponse<TItemResult,TResponse>`, for the same reason — keeping the `Success`/`Message`/`ErrorCode`/`Ok`/`Fail`/`ToActionResult()` envelope without the `BaseItemResult` constraint. The four action commands (trigger/remove/requeue/delete) validate only that the id string isn't empty, then rely on `IHangFireService`'s methods returning `false` for an unknown id to produce a `NotFound` response — the operation itself is the lookup, so there is no validation handler; the id itself is the route's `[RequiredText]`.

**`NDISSupportCatalogueImports/` uploads a file and hands off the real work to a Hangfire job — the upload command itself only stores metadata.** `UploadNDISSupportCatalogueImportCommandHandler` takes a file its controller parameter's `[UploadedFile]` has validated (`.csv`/`.xlsx`, ≤25 MB, a fixed limit — deliberately not reusing `CmsBlazor.Storage`'s per-provider options, since only one of `AzureBlobStorageOptions`/`FileSystemStorageOptions` is registered in DI depending on the active provider and neither is safely injectable as a common base type), uploads the raw bytes via `IFileStorageService` (same blob-name convention as `Files`), persists a `NDISSupportCatalogueImportEntity` row (`Status = Pending`), and **only after** `ExecuteInTransactionAsync` returns (i.e. after commit) calls `IBackgroundJobClient.Enqueue<NDISSupportCatalogueImportProcessor>(p => p.ProcessAsync(entity.Id))` — enqueuing from inside the transaction lambda would race the job against the commit. `NDISSupportCatalogueImportProcessor` (`BackgroundJobs/`) is registered directly in `Program.cs` (`services.AddScoped<NDISSupportCatalogueImportProcessor>()`) so Hangfire's activator can resolve it; its `ProcessAsync(Guid importId)` takes no `CancellationToken` (Hangfire doesn't support a plain one in job signatures). It downloads the blob, parses it via `BackgroundJobs/Parsing/SupportCatalogueFileReader` (CSV: a hand-rolled RFC4180-ish reader; XLSX: ClosedXML, picking the "Current Support Items" worksheet by name or falling back to the first sheet) into header-name→string rows, validates required headers fail-fast, maps each row via `SupportCatalogueRowMapper` (matching the source workbook's exact column headers, including its inconsistent casing/punctuation — e.g. the trailing "." on "Short Notice Cancellations."), then upserts by natural key — `SupportCategoryNumber`, `RegistrationGroupNumber`, `SupportItemNumber`, `(NDISSupportItemId, Jurisdiction)` — with existing rows preloaded into dictionaries up front to avoid a query per row. **Deliberately not one transaction for the whole import**: rows are chunked into batches of `SaveChangesBatchSize` (50, via `IEnumerable<T>.Chunk`), and each batch commits in its own `ExecuteInTransactionAsync` call — a failure partway through a large import only rolls back its own in-flight batch, batches that already committed stay committed, and no single transaction holds locks for the whole import's duration. The trade-off is that the import is no longer atomic end-to-end: a failure can leave a partially-imported catalogue. To make that visible rather than silent, `NDISSupportCatalogueImportEntity.SucceededRowCount` is updated **inside the same transaction** as each batch's data (so the count and the data it describes commit together), and `FailAsync` reports "partially completed (N of Total rows committed)" when a later batch fails instead of an opaque all-or-nothing failure. The change tracker is deliberately **not** cleared between batches — the lookup dictionaries hold live references to tracked entities reused across the whole loop (e.g. two rows sharing a `NDISRegistrationGroup`), and clearing would detach them, silently dropping mutations to that same instance in a later batch. Row-level parse failures (distinct from batch/DB failures) don't abort anything — they're collected upfront and summarized into `ErrorMessage`/`FailedRowCount`, and the import only becomes `Failed` outright if zero rows parsed, the file/headers are structurally wrong, or an unhandled exception occurs during a batch. Only the "Current Support Items" layout is supported (`CatalogueStatus` is hardcoded to `Current` for every imported row) — Legacy-format imports aren't handled by this feature.

**PublicSite's catalogue reads address rows by NDIS natural key, not internal `Guid`.** `NDISSupportCategories/` is a plain paginated list. `NDISSupportItems/`'s only query is `GetNDISSupportItemsBySupportCategoryNumberQuery(int supportCategoryNumber, …)`, filtering via the navigation (`i.NDISSupportCategory.SupportCategoryNumber == …`) rather than requiring the caller to know a category's `Guid`; it additionally applies `.Where(i => i.Prices.Any())` **before** the count/paging calls, so an item with no price rows is excluded from `totalCount` as well as from the page — a consumer browsing to build an estimation can't select something unpriceable. `NDISSupportItemPrices/`'s only query is `GetNDISSupportItemPricesBySupportItemNumberQuery(string supportItemNumber, …)`, joining on `p.NDISSupportItem.SupportItemNumber` for the same reason. Neither exposes a get-by-`Guid` route.

**`Estimations/` is the first PublicSite write feature, and it persists an object graph rather than a flat list.** `StoreEstimationCommand(List<StoreEstimationSupportItemPriceRequest>)` returns `EstimationResponse` via `BaseHandler<EstimationItemResult, EstimationResponse>` — deliberately **not** `BasePaginatedHandler`, since the endpoint creates exactly one `Estimation` that *contains* a list, rather than returning a page of independent items. The handler validates that every `Quantity > 0` and that every `LiveNDISSupportItemPriceId` resolves (a `NotFound` listing the unknown ids, rather than letting the FK surface as a `DbUpdateException`), captures the consumer from `IIdentityContext<ConsumerIdentityEntity>.CurrentUser`, builds one `EstimationEntity` with its `EstimationSupportItemPrices` collection populated, and calls `AddAsync` on **the header only** — EF cascades the inserts, so all lines persist in the same `SaveChangesAsync`. Each line **snapshots** the price/item values (`NDISSupportItemId`/`SupportItemNumber`/`Jurisdiction`/`PriceLimit`/`Subtotal`) from the looked-up `NDISSupportItemPriceEntity` at build time (§3.2.3), and sets only the `LiveNDISSupportItemPriceId` FK — it never attaches the `LiveNDISSupportItemPrice` navigation onto the new line. Consequently the price lookup is `AsNoTracking()` (a pure read; nothing from it enters the new graph, so there's no re-insertion risk), and `EstimationTransformationExtensions.ToItemResult()` reads entirely from the line's own snapshot columns — the `LiveNDISSupportItemPrice`/`NDISSupportItem` navigations are never dereferenced to build the response. (An earlier version did the opposite — tracked lookup, navigation assigned onto the line, `ToItemResult()` reading through it — which is why the snapshot change also removed that whole tracked-query subtlety.)

`UpdateEstimationFavouriteCommand(Guid Id, UpdateEstimationFavouriteRequest)` backs `PUT /api/estimation/v1/{id}/favourite` — toggling only `IsFavourite`. It loads the estimation **tracked** and **scoped to the current consumer** (`e.Id == command.Id && e.ConsumerId == consumer.Id`); a mismatch returns `NotFound` (not `Forbidden`), so one consumer can neither flip another's favourite flag nor learn that their estimation exists. It `Include`s only the lines collection — not the deep `LiveNDISSupportItemPrice`/`NDISSupportItem` navigations — since the snapshot columns make those unnecessary for the response.

`GetMyEstimationsQuery(SearchCriteriaEstimationRequest)` backs `GET /api/estimation/v1` and is the feature's only read — `BasePaginatedHandler<EstimationItemResult, EstimationPaginatedResponse>`, and the **same owner-scoping rule as the favourite command**: the base queryable is filtered by `e.ConsumerId == consumer.Id` *before* anything else, so paging/sorting/search can never widen it to another consumer's rows. It is the one paginated read in this codebase that **cannot** be a pure SQL projection: `ToItemResult()` reads the already-loaded `EstimationSupportItemPrices` collection, so the query `Include`s the lines and materializes entities with `ToListAsync` before mapping in memory — unlike `NDISSupportCategories`' `ToItemResultQueryable()`. It is still `AsNoTracking()` (a pure read). Both counts (`totalCount` before search criteria, `totalFilteredCount` after) are computed within the consumer-scoped queryable, so neither leaks the global row count.

### 3.8 Web API Layer

All three APIs follow the same composition: thin `[ApiController]` controllers (route `api/[controller]/v1`) dispatch via `IMediator.Send(...)` and return `result.ToActionResult()`. The `CmsExceptionFilterAttribute` is registered globally. MediatR registration is **namespace-filtered** so each API only loads its own handlers:

```csharp
cfg.TypeEvaluator = t => t.Namespace?.StartsWith("CmsBlazor.BusinessCommands.BackOffice") ?? false;
```

**Authorization wiring:** authorization is the combined per-domain attribute applied **per controller/action** (there is no global authorize filter; only `CmsExceptionFilterAttribute` is global).
- **BackOffice WebApi** decorates each controller with `[CmsBackOfficeAuthorize(...roles)]`.
- **PublicSite WebApi is mixed, not uniformly anonymous** — `[AllowAnonymous]` is now the exception there, applied per controller rather than assumed:
  - `PagesController` — class-level `[AllowAnonymous]` (published CMS content is genuinely public).
  - `NDISSupportCategoriesController`, `NDISSupportItemsController`, `NDISSupportItemPricesController`, `EstimationController` — class-level `[CmsPublicSiteAuthorize]` with **no roles**, i.e. any authenticated consumer whose token carries the PublicSite issuer/audience. The NDIS catalogue is browsed as a logged-in consumer (it feeds `Estimation` submission, which is inherently per-consumer), so these are not public reads.
  - **`EstimationController` needs no per-action override** — every action, including `StoreEstimation`, `ShareConsumer` and `RemoveSharedConsumer`, stays at the class-level `[CmsPublicSiteAuthorize]`: any authenticated consumer may create an estimate or manage sharing on one they own, scoped by `OwnerId` inside the handler rather than by role.
  - A new PublicSite controller should therefore start from `[CmsPublicSiteAuthorize]` and only drop to `[AllowAnonymous]` when the content is deliberately public — not the other way round.
- **Identity WebApi** accepts both issuers and applies its authorize attributes **per action, never at the class level**. `BackOfficeAuthController`/`PublicSiteAuthController` carry only `[ApiController]`, `[Route("api/{domain}/auth")]`, and `[EnableRateLimiting("auth")]` at the class level. `refresh`/`revoke` each carry `[CmsBackOfficeAuthorize]` / `[CmsPublicSiteAuthorize]` (no roles — auth + issuer/audience only), pinning them to the matching domain token; `login`/`register` carry only `[CmsPartnerAuthorize("{domain}.auth.{action}")]`, so they take no user token but require an authenticated partner. Note there is **no** `[AllowAnonymous]` attribute anywhere on these controllers — with no global authorize filter, an action is anonymous simply by not carrying a `Cms*Authorize` attribute. This per-action placement is deliberate: hoisting the domain attribute to the class level would break `login`/`register`, and "fixing" that with a class-level `[AllowAnonymous]` would silently disable authorization on `refresh`/`revoke` too, since `BaseCmsAuthorizeAttribute` reads aggregated endpoint metadata (the same hazard called out for `PartnersController` above). `POST /api/partner/token` (`PartnerAuthController`) carries class-level `[AllowAnonymous]` (client-credentials exchange with manual verification) — it's the only action in that controller.
- **BackOffice WebApi**'s `PartnersController` (`api/partners/v1`) is full CRUD (list/get/create/update/delete) plus domain-specific rotate/status, class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]` — no anonymous actions, so no class-vs-action `[AllowAnonymous]` hazard there.
- **BackOffice WebApi**'s `FilesController` (`api/files/v1`) is full CRUD plus `GET .../{id}/download`, class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor, BackOfficeRoles.Author)]`. `download` is the one action that doesn't return `.ToActionResult()` — see §3.7.
- **BackOffice WebApi**'s `HangFireController` (`api/hangfire/v1`) manages jobs Hangfire persists in `cms_blazor` (Database.Cms — `AddHangfire`'s `UsePostgreSqlStorage` now points at `PostgresConnection`, not `BackOfficeIdentityConnection`), class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`. It's separate from, and doesn't replace, the Hangfire dashboard (`/hangfire`, `app.UseHangfireDashboard()`) — the dashboard stays available for visual/manual inspection; this controller exists for programmatic/CQRS-conformant job management. Route ids are plain `string` (`{id}`, not `{id:guid}`), since Hangfire job/recurring-job ids aren't Guids.
- **BackOffice WebApi**'s four NDIS controllers — `NDISSupportCategoriesController` (`api/ndissupportcategories/v1`), `NDISRegistrationGroupsController` (`api/ndisregistrationgroups/v1`), `NDISSupportItemsController` (`api/ndissupportitems/v1`), `NDISSupportItemPricesController` (`api/ndissupportitemprices/v1`) — are each full CRUD, class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]` (catalog-structure data, not day-to-day content — no `Author`, unlike `Files`/`Pages`).
- **BackOffice WebApi**'s `NDISSupportCatalogueImportsController` (`api/ndissupportcatalogueimports/v1`, same `Admin`/`Editor` gating) is upload + status only (`POST`, `GET`, `GET .../{id}`) — no `PUT`/`DELETE`; the actual catalogue processing happens off-request in `NDISSupportCatalogueImportProcessor` (§3.7).

| API | Auth | Controllers / Endpoints |
| --- | --- | --- |
| BackOffice | `[CmsBackOfficeAuthorize(roles)]` per controller | `Pages` (Admin/Editor/Author), `Users` (Admin), `Consumers` (Admin), `Partners` (Admin), `Files` (Admin/Editor/Author), `HangFire` (Admin), `NDISSupportCategories`/`NDISRegistrationGroups`/`NDISSupportItems`/`NDISSupportItemPrices`/`NDISSupportCatalogueImports` (Admin/Editor) — `GET/POST/PUT/DELETE /api/{controller}/v1`; `Partners` adds `POST .../{partnerId}/rotate`, `POST .../{partnerId}/status`; `Files` adds `GET .../{id}/download`; `HangFire` is `GET overview`, `GET/POST/DELETE recurring-jobs[/{id}/trigger]`, `GET jobs`, `POST jobs/{id}/requeue`, `DELETE jobs/{id}`; `NDISSupportCatalogueImports` is `GET`/`GET {id}`/`POST` only (no update/delete) |
| PublicSite | `Pages` anonymous; catalogue + `Estimation` require a consumer token (`[CmsPublicSiteAuthorize]`, no roles) | `Pages` — `GET /api/pages/v1`, `GET /api/pages/v1/{id}`; `NDISSupportCategories` — `GET /api/ndissupportcategories/v1`; `NDISSupportItems` — `GET /api/ndissupportitems/v1/category/{supportCategoryNumber:int}` (priced items only); `NDISSupportItemPrices` — `GET /api/ndissupportitemprices/v1/item/{supportItemNumber}`; `Estimation` — `GET /api/estimation/v1` (the current consumer's own, paginated), `POST /api/estimation/v1`, `PUT /api/estimation/v1/{id}/favourite` |
| Identity | partner-gated register/login; domain-pinned refresh/revoke | `POST /api/partner/token` (client credentials, anonymous); `POST /api/{backoffice|publicsite}/auth/{register|login|refresh|revoke}` |

### 3.9 Web UI Layer (`CmsBlazor.BackOffice.WebUI` / `CmsBlazor.PublicSite.WebUI`)

Two **Blazor Web Apps** (`AddRazorComponents().AddInteractiveServerComponents()`, i.e. Interactive
Server / circuit-based) that consume the APIs above. Despite the solution name, these are the first
and only Blazor projects here — and they are deliberately **outside** the layered architecture.

**They hold zero project references.** Neither touches `Core`, `BusinessCommands`, `Database.*`, or
`Security`; both call the WebApis over HTTP exactly as a third-party client would, and re-declare
the JSON contracts they consume as local DTOs under `Models/`. `Models/ApiEnvelope.cs` in each
project mirrors `BaseApiResponse<T>` / `BasePaginatedResponse<T,T>` by hand (`Data`, `Success`,
`Message`; `PaginatedData<T>` with `Items`/`TotalCount`/`TotalFilteredCount`), and every error as
`ApiProblem` (the ValidationProblemDetails `title`/`status`/`errors`, `ToMessage()` for display). This
duplication is the point, not an oversight: adding a `ProjectReference` would make the UI a
compile-time consumer of back-end internals and silently convert a headless CMS into a coupled
monolith. It also means **a breaking API contract change will not fail the UI build** — only a
test or a runtime call will catch it (§9).

The two projects are near-mirror images (same layout, same service shapes, same layout components
`MainLayout`/`AuthLayout`/`NavItem`/`ReconnectModal`). A change to one is usually needed in the
other; check before assuming otherwise.

| Concern | BackOffice.WebUI | PublicSite.WebUI |
| --- | --- | --- |
| Routed pages | `/` Dashboard, `/login`, `/pages`, `/users`, `/consumers`, `/partners`, `/support-catalogue`, `/catalogue-imports` | `/` Dashboard, `/login`, `/register`, `/categories`, `/search`, `/estimates`, `/favourites`, `/useful-links`, `/help` |
| Auth API client | `AdminAuthApiClient` (login only — no self-registration; admins are provisioned via `UsersController`) | `ConsumerAuthApiClient` (register + login) |
| Resource API client | `BackOfficeApiClient` | `PublicSiteApiClient` |
| Current-user accessor | `CurrentAdminAccessor` / `AdminClaimTypes` | `CurrentConsumerAccessor` / `ConsumerClaimTypes` |

**Two different tokens flow through these apps, and conflating them is the main hazard:**

| | `PartnerTokenClient` | `Current{Admin,Consumer}Accessor` |
| --- | --- | --- |
| Represents | **the app itself** (its own partner identity, config section `Partner`) | **the signed-in human** |
| Lifetime | `AddSingleton` — one cached RS256 token for the whole process | `AddScoped` — per circuit/request |
| Source | `POST /api/partner/token` on Identity.WebApi | the auth cookie's claims, stashed at sign-in |
| Used for | gating `login`/`register` (`X-Partner-Token` + `X-Scope`) | every resource call (`Authorization: Bearer`) |

- **`PartnerTokenClient` must be a true singleton, so it cannot be a typed `HttpClient`.**
  `AddHttpClient<TClient>()` registers typed clients as **transient**, which would give every
  resolution a fresh instance and a fresh (empty) token cache. Instead a *named* client
  (`HttpClientNames.Identity`) is registered and the class takes `IHttpClientFactory`, letting it
  be `AddSingleton`. It refreshes under a `SemaphoreSlim` with double-checked caching and a
  1-minute expiry safety margin.
- **Resource clients never cache a user token.** Every `BackOfficeApiClient`/`PublicSiteApiClient`
  method takes the access token as an explicit first parameter, because it varies per signed-in
  user — the opposite of the partner token's single process-wide identity.
- `X-Partner-Public-Key` is sent with the PEM's newlines **collapsed to spaces**. Kestrel rejects
  raw embedded newlines in a header value (obsolete HTTP/1.1 line folding) while .NET's PEM parser
  tolerates spaces on receipt. The same one-line form appears in `TestConfig.PartnerPublicKeyOneLine`
  and the `run-cmsblazor` skill's `PUBLIC_KEY_ONELINE`.

**Authentication is a cookie here, not a JWT.** `AddAuthentication(CookieAuthenticationDefaults)`
with `/login` as `LoginPath`, 2-hour sliding expiry. The CmsBlazor JWT obtained from Identity.WebApi
is stored *inside* that cookie as a claim (`AdminClaimTypes.AccessToken` /
`ConsumerClaimTypes.AccessToken`) and read back out for API calls.

**Sign-in lives in minimal-API endpoints, not in a component** (`Endpoints/AccountEndpoints.cs`,
`MapAccountEndpoints()` → `POST /account/{login,register,logout}`, each `.DisableAntiforgery()` and
posted from a static-rendered form). Signing a cookie in requires the real `HttpContext` of the
initiating request; an already-established Blazor Server circuit no longer has one. This mirrors how
the official ASP.NET Core Identity Blazor template structures `Account/Login`. The JWT's claims are
read (**not** validated — these are the app's own just-issued tokens from a call it trusts) with
`JwtSecurityTokenHandler`, which is why `System.IdentityModel.Tokens.Jwt` is the only NuGet
dependency either project has.

**Nullable reference types are `enable`d in both WebUI projects**, unlike the 14 back-end projects
which all `disable` it. `string?` is correct here and a warning there.

**Their `Dockerfile`s deliberately skip the standard restore-caching split.** The usual "copy
`.csproj` → `dotnet restore` → copy source → `dotnet publish --no-restore`" layering is wrong for a
Blazor Web App: `restore` computes and caches the static web assets manifest from what is on disk
*at restore time*, so restoring with only the `.csproj` present bakes a manifest missing the
framework-provided `_framework/blazor.web.js`. `publish --no-restore` then trusts that stale
manifest, the file never reaches the image, and **no interactive event can reach the server** — with
no server-side error to point at the cause. Both Dockerfiles copy full source and run a single
`dotnet publish` (implicit restore). Don't "optimize" this back.

---

## 4. Database Architecture

| Database | Connection key | Contents | Consumed by |
| --- | --- | --- | --- |
| `cms_blazor` | `PostgresConnection` | `Pages`, `Files` (upload metadata only — bytes in Azure Blob Storage), NDIS Support Catalogue reference tables (§3.2.1: `NDISSupportCategories`, `NDISRegistrationGroups`, `NDISSupportItems`, `NDISSupportItemPrices`), `NDISSupportCatalogueImports` (§3.2.2, bytes in blob storage same as `Files`), `Estimations` + `EstimationSupportItemPrices` (§3.2.3), `ChangedTrackings`, Hangfire tables. **Table identifiers are suffix-less and plural** (§3.2) | BackOffice.WebApi, PublicSite.WebApi |
| `cms_backoffice` (schema `backoffice`) | `BackOfficeIdentityConnection` | Admin users/roles/tokens (5 roles); `Partners` (M2M API clients) | BackOffice.WebApi, Identity.WebApi |
| `cms_consumer` (schema `consumer`) | `ConsumerIdentityConnection` | Consumer users/roles/tokens (1 seeded role) | PublicSite.WebApi, Identity.WebApi |

Features: PostgreSQL stored procedure for changed-tracking, global soft-delete query filters, JSON columns for audit snapshots, unique `Slug` constraint on `Pages`, schema isolation per identity domain.

**Table naming across all three databases** follows the suffix-less, pluralized convention (§3.2). In practice `cms_blazor` is where it does most of the work — in the two identity databases the only project-defined entity affected was `ChangedTrackingEntity` (now `ChangedTrackings`), since the ASP.NET Identity tables (`AspNetUsers`, `AspNetRoles`, …) and `Partners` were already plural and suffix-free.

### 4.1 Seeding via migrations (`CmsBlazor.Core/Sql/`)

Some data is bootstrapped by **migrations running embedded SQL**, not by application code or a
separate seeding step. `CmsBlazor.Core` marks `Sql/**/*.sql` as `EmbeddedResource`, and
`CmsBlazor.Core.Utilities.Migration.ReadEmbeddedSql(name, schema)` loads one by suffix match
(substituting a `cms_schema.` placeholder for the target schema). A migration's `Up` runs the
`create_*` script and its `Down` the matching `drop_*` one.

| Script | Migration | Seeds |
| --- | --- | --- |
| `Sql/Procedures/create_changed_tracking.sql` | `AddChangedTrackingProcedure` — **in all three** `Database.*` projects | The changed-tracking stored procedure |
| `Sql/Admin/create_backoffice_admin.sql` | `SeedBackOfficeAdmin` (`Database.BackOfficeIdentity`) | All 5 `BackOfficeRoles` rows + a bootstrap admin, `admin@ndispricingtool.local` / `Admin@12345` |
| `Sql/Partners/create_webui_partners.sql` | `SeedWebUiPartners` (`Database.BackOfficeIdentity`) | The `backoffice-webui` and `public-site-webui` partner rows |

Three consequences worth knowing:

- **`cms_backoffice` is not empty after migration.** BackOffice has no self-registration by design,
  and `CreateUserCommandHandler` rejects any role name that isn't already a row in `AspNetRoles` —
  so *something* has to exist before `UsersController`'s Admin-gated endpoints, or BackOffice.WebUI's
  login page, can be used at all. That bootstrap credential is committed deliberately; it must be
  changed in any real environment, and there is no forced-reset flow.
- **The WebUI partner rows and the WebUI `appsettings.json` values are two halves of one credential**
  and must be regenerated together. Rotating one without the other breaks that UI's login.
- **Seeding SQL is duplicated with `tests/E2ESeedData/`, on purpose.**
  `tests/E2ESeedData/seed-backoffice-admin.sql` and `Sql/Admin/create_backoffice_admin.sql`
  bootstrap the same admin with the same credentials, as separate files. Keep it that way: the E2E
  fixture's copy is test fixture data whose lifecycle is the test suite's, and pointing it at the
  migration's embedded resource would couple the suite to migration history. Write new
  both-contexts seed data twice rather than sharing one file.

`create_backoffice_admin.sql` is also a good example of **deliberately partial idempotence**: the
role and user `INSERT`s are each `ON CONFLICT DO NOTHING`, but the final `AspNetUserRoles` link is
not — so re-running against an already-bootstrapped database fails loudly on the FK rather than
silently linking a freshly-generated role id to a pre-existing user. Re-seeding isn't idempotent
and shouldn't pretend to be.

---

## 5. Security & Token Flow

- **Per-domain JWT** isolation: separate secret keys, issuers, and audiences prevent cross-domain token reuse.
- **Issuer/audience pinning + roles**: the combined `Cms*AuthorizeAttribute` (`BaseCmsAuthorizeAttribute`) enforces that each surface only accepts its own domain's token (defense in depth on top of JWT bearer validation), stops a BackOffice token from being used on PublicSite endpoints (and vice versa) on the multi-issuer Identity API, and optionally requires one of the listed roles (e.g. `Users`/`Consumers` → `Admin`, `Pages` → `Admin`/`Editor`/`Author`). Role claims are emitted one-per-role.
- **Refresh tokens**: SHA256-hashed before storage in `AspNetUserTokens`; rotated on every refresh; revocable.
- **Algorithm pinning**: `GetPrincipalFromExpiredToken` requires `HmacSha256` (mitigates algorithm-confusion).
- **Rate limiting**: the Identity API applies a fixed-window limiter (`[EnableRateLimiting("auth")]`) to the auth controllers — bucketed per access token (`jti`) for token-bearing requests (`refresh`/`revoke`) and per client IP for anonymous requests (`register`/`login`); limits are configurable under `RateLimiting:Auth` (default 10 req/60 s). `UseRateLimiter` runs after `UseAuthentication` so the token's `jti` is available.
- **Partner (M2M) auth**: a fixed `PartnerId` + `PartnerSignature` credential (issued once at provisioning, plus the partner's `PublicKeyPem` sent in the `X-Partner-Public-Key` header; no per-request signing) gates the otherwise-anonymous `register`/`login` endpoints via `[CmsPartnerAuthorize("scope")]`. `PartnerSignature` is a genuine RSA-SHA256 signature over `"{PartnerId}:{SecretHash}"`, verified three ways (stored-value compare + `RSA.VerifyData` + public-key match). On success the server issues an RS256 JWT signed with that partner's own key. Each partner has its own RSA keypair on `PartnerEntity` (`PublicKeyPem` + `SecretHash`-encrypted `EncryptedPrivateKeyPem`); the `PartnerJwt` section holds only issuer/audience/expiration.

```
User auth:
  Login:   email+password → validate → BuildClaimsAsync → access + refresh token → store hash → return
  Refresh: (expired) access + refresh → GetPrincipalFromExpiredToken → verify hash → rotate → return new pair
  Revoke:  access + refresh → verify hash → remove stored token

Partner auth (fixed credential + per-partner JWT keys):
  Provision: [BackOffice.WebApi] POST /api/partners/v1 (Admin) → generate RSA keypair → SecretHash = SHA256(secret) → PartnerSignature = RSA-sign("{PartnerId}:{SecretHash}", privateKey) → passphrase = HMAC-SHA256(PrivateKeyPepper, SecretHash) → store SecretHash/PartnerSignature/keys (private key encrypted with passphrase, NOT SecretHash directly) → return PartnerSignature+PublicKeyPem to partner (once)
  Rotate:    [BackOffice.WebApi] POST /api/partners/v1/{id}/rotate (Admin) → same as Provision, overwrites the row → old PartnerSignature immediately invalid (wrong PublicKeyPem + no longer the stored value)
  Deactivate: [BackOffice.WebApi] POST /api/partners/v1/{id}/status (Admin) → IsActive=false → blocks future /token calls AND kills already-issued access tokens (CmsPartnerAuthorizeAttribute re-checks IsActive per request)
  (Provision/Rotate/Deactivate run in BackOffice.WebApi; Token/Call below run in Identity.WebApi — both hosts must share the same PartnerJwt:PrivateKeyPepper)
  Token:     PartnerId + PartnerSignature (body) + PublicKeyPem (X-Partner-Public-Key header) → VerifyPartnerCredentials (header key == stored PublicKeyPem AND PartnerSignature == stored AND RSA.VerifyData("{PartnerId}:{SecretHash}", signature, publicKey)) → sign RS256 JWT with partner's private key (decrypted via HMAC-SHA256(PrivateKeyPepper, SecretHash); scope claim) → return
  Call:      X-Partner-Token + X-Scope → read sub → load partner (IsActive) → verify RS256 with that partner's public key → scope granted (token) AND requested (header) → allow
```

---

### 5.1 Consumer password flows

Four separate paths, each with a different gate — conflating them is the main hazard:

| Flow | Endpoint(s) on Identity.WebApi | Gate |
| --- | --- | --- |
| Forgot password (self-service) | `forgot-password` → `forgot-password/verify-otp` → `reset-password/send-otp` → `reset-password` | one `[CmsPartnerAuthorize]` **scope per step** |
| Change password (signed in) | `change-password` | `[CmsPublicSiteAuthorize]` — no partner scope, no OTP |
| Admin-triggered reset | `POST /api/consumers/v1/{id}/reset-password` (**BackOffice.WebApi**) | `[CmsBackOfficeAuthorize(Admin)]` |
| Forced change after that reset | `change-password` | `MustChangePassword` / `TemporaryPasswordExpiresAt` on the consumer |

The self-service flow lives in `IConsumerPasswordResetService` / `ConsumerPasswordResetService`
(`PublicSite.Security`) rather than a CQRS feature — it is auth infrastructure, like the Identity
auth controllers that call it. Design points worth preserving:

- **Two independent OTPs, not one.** The first proves inbox ownership before a reset *link* (an
  ASP.NET Identity password-reset token in a URL, 15-minute expiry) is emailed; the second is sent
  when the consumer lands on the reset page and is checked immediately before the password changes.
- **Steps 1–2 are deliberately non-enumerating**: they respond identically whether or not the email
  belongs to a real account. Steps 3–4 may be specific, since they operate on a token that already
  proves the caller received a real email.
- `PasswordResetOptions.PublicSiteWebUiBaseUrl` is the base for the emailed link, so it must be
  reachable **from the consumer's browser** — never an internal Docker service name.
- Login rejects a temporary password once `TemporaryPasswordExpiresAt` passes, so an admin-set
  password can't remain valid indefinitely.

**Partner scopes are now seven**, four of them added for this flow
(`publicsite.auth.forgotpassword`, `.forgotpassword.verify`, `.resetpassword.otp`,
`.resetpassword`). A partner provisioned with only the original three logs in fine and then 403s
on forgot-password — see the `generate-partner-sql` skill.

## 6. Design Patterns Inventory

| Pattern | Implementation |
| --- | --- |
| CQRS | MediatR; per-surface namespace-filtered handlers (BackOffice and PublicSite each load only their own) |
| Repository | `IBaseRepository<TEntity,TDataExecution,TUserIdentity>` + sealed concretes |
| Unit of Work | `BaseUnitOfWork<TDbContext,TUserIdentity>` + typed UoW interfaces |
| Execution Query | `IDataExecutable<TEntity>` / `BaseDataExecution<,>` separates "how to execute" from repositories |
| Template Method | `BaseTokenService<,>`, `BaseHandler<,>` |
| Soft delete | `ISoftDeletable` + global query filter |
| Audit trail | `IAuditable` + `ChangedTrackingEntity` JSON snapshots |
| Strategy (security) | `IIdentityContext<T>` per domain (sealed `BackOfficeIdentityContext` / `ConsumerIdentityContext`) |
| Partner M2M auth | Client-credentials + RS256 `PartnerTokenService`; `CmsPartnerAuthorizeAttribute` scope gate |
| Combined authorization attribute | `BaseCmsAuthorizeAttribute` (`Attribute, IAsyncAuthorizationFilter`) + sealed `Cms{BackOffice|PublicSite}AuthorizeAttribute` — authN + issuer/audience + role enum in one |
| Global exception filter | `CmsExceptionFilterAttribute` → `ExceptionResponse` |
| Attribute-driven validation | `[CommandDataValidationMethod]` + reflection |
| Backend-for-frontend (UI) | `BackOfficeApiClient` / `PublicSiteApiClient` — typed HTTP clients over the public API, no project reference (§3.9) |
| Cached client credentials | singleton `PartnerTokenClient` (double-checked `SemaphoreSlim` refresh, expiry safety margin) vs. scoped per-user token accessors |
| Disposable test environment | `E2EFixture` / `FunctionTestFixture` — Testcontainers builds, runs and removes every container/image per run (§9) |

---

## 7. Adding a New Feature/Entity (end-to-end)

Adding an entity (e.g., `Article`) touches every layer. Mirror the existing `Pages` feature:

1. **Database.Cms** — `ArticleEntity : BaseEntity, ISoftDeletable, IChangedTrackable`, `ArticleStatus` enum, `CmsDbContext` config (**`entity.ToTable("Articles")`** — the suffix-less, plural table name is explicit, never inferred; plus keys, indexes, constraints) + EF migration.
2. **DataExecutionQueries** — `IArticleExecution : IDataExecutable<ArticleEntity>` + `ArticleExecution : BaseDataExecution<CmsDbContext,ArticleEntity>`.
3. **DataExecutionQueries** — `IArticleRepository<TUserIdentity>` + sealed `BackOffices/ArticleRepository` and `PublicSites/ArticleRepository`.
4. **DataExecutionQueries** — add `ArticleRepository` to the relevant UoW interface(s) and implementation(s).
5. **DataExecutionQueries** — register repositories in `ServiceCollectionExtension`.
6. **BusinessCommands** — Requests/Responses/`ItemResult`/Enums + transformations.
7. **BusinessCommands** — `*Command`/`*Query` records + handlers.
8. **BusinessCommands** — validation handlers + static request validations.
9. **WebApi** — `ArticlesController` (`[Route("api/[controller]/v1")]`; decorate with `[CmsBackOfficeAuthorize(...roles)]` — there is no global filter. On PublicSite, default to `[CmsPublicSiteAuthorize]` and use `[AllowAnonymous]` only when the content is deliberately public, as `Pages` is — §3.8).
10. **Mirror the feature on PublicSite** when it needs to be exposed there, and optionally add Hangfire background jobs.
11. **Tests** — add an E2E fact under `tests/CmsBlazor.E2E.Tests/<Host>/<Controller>ControllerTests.cs`. For a read endpoint over pre-existing data, seed it via a new `tests/E2ESeedData/*.sql` wired into `E2EFixture.SeedDatabaseAsync` (see the `e2e-endpoint-test` skill) rather than creating rows through the API inside the test.
12. **WebUI (only if the feature needs a UI)** — add the DTO to that project's `Models/`, a method to `BackOfficeApiClient`/`PublicSiteApiClient`, and a routed `.razor` page. Remember there is **no project reference** (§3.9): the DTO is a hand-written mirror of the API's response shape, and nothing will fail at compile time if the two drift.

> Roughly ~40 files per full feature. Follow naming conventions strictly — see [.github/copilot-instructions.md](.github/copilot-instructions.md).

---

## 8. Known Risks / Production Hardening

| Area | Risk | Action |
| --- | --- | --- |
| CORS | `AllowAll` on all APIs | Restrict origins per environment |
| JWT secrets | Placeholder keys in `appsettings.json` | Use secrets manager / env vars |
| Partner private keys — **mitigated** | Each partner's private key is stored as `EncryptedPrivateKeyPem`, wrapped with a passphrase derived via `HMAC-SHA256(PrivateKeyPepper, SecretHash)` (`PartnerJwtOptions.PrivateKeyPepper`) rather than `SecretHash` directly. `PrivateKeyPepper` lives only in config/env, never in the `Partners` table, so a DB-read-only compromise (dump/backup/read replica) exposes `SecretHash` but is no longer sufficient by itself to decrypt the key — the pepper must also be compromised. Residual: a full app-server compromise (config + DB) still exposes everything; the pepper itself isn't in a KMS/HSM | If stronger isolation is needed later, move to KMS-backed envelope encryption (per-partner DEK wrapped by a cloud KMS KEK) so decryption requires a live, audited KMS call, not just a config value; the token→partner lookup means a token is only as trustworthy as the `sub`-based DB resolution (mitigated by `sub == PartnerId` + `IsActive` checks) |
| Partner credentials are static bearer secrets — **partially mitigated** | `PartnerId`/`PartnerSignature` are fixed at provisioning and replayed unchanged on every `POST /api/partner/token` call — no per-request signing, nonce, or timestamp, so a captured pair is valid until rotated; the `X-Partner-Public-Key` header is a public value, not a secret factor. Rotation/revocation tooling now exists in `BackOffice.WebApi`'s `PartnersController` (`POST /api/partners/v1/{id}/rotate`, `.../status`, both `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`), so a captured credential's exposure window is bounded by *operational* response time, not by an inherent expiry — there's still no automatic detection that a leak occurred | Require TLS end-to-end (verify `UseHttpsRedirection`/HSTS are enforced outside Development); treat `PartnerSignature` as a secret (audit that it's never logged, e.g. in `CmsExceptionFilterAttribute` or request logging); rely on `[EnableRateLimiting("auth")]` plus `IsActive` to limit blast radius; consider alerting on `/token` failures per `PartnerId` to detect credential-stuffing against a leaked pair |
| DB credentials | Hardcoded in `appsettings.json` | Externalize via configuration providers |
| Authorization | Authentication, issuer/audience pinning, and role authorization enforced by the combined `Cms*AuthorizeAttribute` (applied per controller) | Seed/assign role records per identity DB; every protected controller must carry the attribute; add finer-grained permission policies as features grow |
| Rate limiting | Identity API auth endpoints throttled (`auth` policy): per access-token `jti` for `refresh`/`revoke`, per IP for anonymous `register`/`login`; configurable via `RateLimiting:Auth` | Extend to other surfaces / add per-account limits as needed |
| File storage — **live credential committed** | `FileStorage:ConnectionString` in `BackOffice.WebApi`'s `appsettings.json` is no longer the Azurite placeholder: it is a **real Azure Storage account key** (`AccountName=sdcasemanagementstorage;AccountKey=…`), in a file this repo commits by convention. It is no longer the *only* non-placeholder secret committed here — `PartnerJwt:PrivateKeyPepper` is now a real base64 value in two hosts, and each WebUI's `Partner:PartnerSignature` is a live credential (see the two rows below) — but it is the only one granting access to a **third-party system**, so it stays the most urgent. The JWT `SecretKey`s remain obvious placeholders (`CHANGE_ME_…`) | **Rotate the key in Azure**, then replace the value with a placeholder and move the real one to user-secrets / env / Key Vault. Note it is a *storage account* key, i.e. full read/write/delete over the account's blobs, not a scoped SAS. Separately: deleted files are soft-deleted only (`DeleteFileCommand` uses `RemoveAsync`) — the blob is never purged, so storage cost grows unbounded until a hard-delete/cleanup path is added |
| Shared model config fans out to all three databases | `CmsBlazor.Core`'s `AddChangedTracking()` / `ApplyEnumToStringConversions()` / `ApplySoftDeleteFilter()` are called by **all three** `DbContext`s, so a change to any of them silently alters `cms_blazor`, `cms_backoffice`, and `cms_consumer` at once — as the `ToTable("ChangedTrackings")` addition did, requiring a migration in each of the three `Database.*` projects (all three are now drift-free) | After touching anything in `CmsBlazor.Core/Extensions`, run `dotnet ef migrations has-pending-model-changes` against **all three** `Database.*` projects, not just the one you were working in — the other two fail silently until someone next adds an unrelated migration there and finds it bundled with a rename they didn't intend |
| Exception detail leakage — `ExceptionResponse` | `CmsExceptionFilterAttribute` runs in **every** environment and serializes `ExceptionResponse.Exception`. Its `[JsonIgnore]` is `Newtonsoft.Json`'s, but the APIs use System.Text.Json (`AddControllers()`, no `AddNewtonsoftJson()`), so that attribute has no effect — the raw exception (message, stack trace, inner exceptions, often SQL/connection detail from EF/Npgsql) is serialized into the HTTP response body, including to anonymous callers on `PagesController` | Switch to `System.Text.Json.Serialization.JsonIgnore`, or drop the `Exception` property from the response entirely and log it only. (Also why a failing endpoint currently returns a `NotSupportedException` about `MethodBase` instead of the real error — System.Text.Json chokes on `Exception.TargetSite`) |
| Partner credentials committed in the WebUI appsettings | Each WebUI's `appsettings.json` carries a **working** `Partner:PartnerSignature` (plus `PartnerId` `backoffice-webui` / `public-site-webui` and its `PublicKeyPem`) in a committed-by-convention file. That signature is a live bearer credential — anyone with the repo can mint partner tokens for those two identities and reach the partner-gated `login`/`register` endpoints | Move `Partner:PartnerSignature` to user-secrets / env / Key Vault and rotate the two partners via `POST /api/partners/v1/{id}/rotate`. These are the *lowest*-privilege partners (auth-gating scopes only, no CMS data access), which bounds but does not remove the exposure |
| `PrivateKeyPepper` drift between config and tooling | The pepper in `BackOffice.WebApi`/`Identity.WebApi` `appsettings.json` was changed to a real base64 value, but `.claude/skills/run-cmsblazor/partner-gen` still defaulted to the old `dev-pepper-CHANGE-ME-in-production` literal. A partner generated with a mismatched pepper **inserts and looks correct**, then fails only later at token issuance, when `GenerateAccessToken` can't decrypt `EncryptedPrivateKeyPem`. The default has been corrected, but the value is still duplicated in two places | Have the generator read `PartnerJwt:PrivateKeyPepper` from `src/CmsBlazor.Identity.WebApi/appsettings.json` (or require it as an explicit argument) instead of hardcoding a copy, so the two cannot drift again |
| Vulnerable transitive packages | `dotnet build` emits NuGet audit warnings: **Newtonsoft.Json 11.0.1** (high, GHSA-5crp-9r3c-p9vr) via `Hangfire.Core`, and **AngleSharp 1.2.0** (moderate, GHSA-pgww-w46g-26qg) via `bunit`. Neither is a direct reference — `Core` already references Newtonsoft.Json 13.0.\* directly | Add an explicit top-level `Newtonsoft.Json 13.0.*` pin (or a `Directory.Packages.props` transitive pin) so Hangfire resolves the patched version; bump `bunit` when a release ships a patched AngleSharp. Neither is reachable from untrusted input today, so this is hygiene rather than an active exposure |
| UI↔API contract has no compile-time check | The WebUI projects re-declare API DTOs locally and hold no project references (§3.9), so a breaking change to a response shape or route compiles cleanly on both sides and fails only at runtime | The E2E suite covers the API side but not the UI's DTOs; extend `CmsBlazor.BackOffice.WebUI.Tests` (or add a PublicSite equivalent) to cover the pages whose contracts change most, and treat a DTO edit on either side as requiring a matching edit on the other |
| `PublicSite.WebApi` references Hangfire but never uses it | Its `.csproj` pulls `Hangfire.AspNetCore`/`Hangfire.PostgreSql`, yet `Program.cs` calls neither `AddHangfire` nor `AddHangfireServer` — only `BackOffice.WebApi` runs jobs | Drop the two package references from `CmsBlazor.PublicSite.WebApi.csproj`; they add attack surface and image size for no function |
| Vulnerable transitive packages | `dotnet build` reports 12 NuGet audit warnings across 3 packages, all transitive and none directly chosen: **Newtonsoft.Json 11.0.1** (high, GHSA-5crp-9r3c-p9vr — via `Hangfire.Core`, and note `Core` separately references 13.0.\* directly), **SSH.NET 2025.1.0** (high, GHSA-q939-rpr3-3284 — via `Testcontainers`, test-only, never shipped), **AngleSharp 1.2.0** (moderate, GHSA-pgww-w46g-26qg — via `bunit`, test-only) | Only the Hangfire one reaches production code. Pin a patched `Newtonsoft.Json` directly in `Integration.HangFireProvider` if the advisory matters for your threat model; the two test-only ones move when `Testcontainers`/`bunit` next update |
| NDIS catalogue import scope | `NDISSupportCatalogueImportProcessor` only understands the "Current Support Items" sheet/column layout — a Legacy-format file, or a file with renamed/reordered columns, fails cleanly (`Status = Failed`, a header-validation `ErrorMessage`) but isn't processed. Uploaded import files are never purged either (same as `Files`) | Add a Legacy-layout mapper (or a format-detection step) if Legacy imports are ever needed; add periodic cleanup for old `NDISSupportCatalogueImportEntity` blobs once imports are no longer needed for audit/reprocessing |

---

## 9. Testing

Two test projects under `tests/`. There is **no CI workflow** — these run on demand.

| Project | Kind | Needs Docker | Scope |
| --- | --- | --- | --- |
| `CmsBlazor.E2E.Tests` | xUnit + Testcontainers | yes | ~68 facts; real HTTP against real API containers, plus the in-process function tests |
| `CmsBlazor.BackOffice.WebUI.Tests` | bUnit | no | Blazor component render tree + event handlers |

```bash
dotnet test tests/CmsBlazor.E2E.Tests
dotnet test tests/CmsBlazor.BackOffice.WebUI.Tests
```

### 9.1 `CmsBlazor.E2E.Tests` — two fixtures, two collections

**`E2EFixture`** (collection `"E2E"`) is genuinely end-to-end and completely self-contained: one
`dotnet test` is the whole workflow, from a clean `docker images` and back to one. `InitializeAsync`:

1. `EnsureImagesExistAsync` — runs `docker compose build <service>` for whichever of
   `stateless-cms-{backoffice,publicsite,identity}-api:latest` are missing (image names are the ones
   Compose derives from the repo directory name + service name, so the suite and the dev stack share
   images and Docker's layer cache), then a best-effort `docker buildx history rm --all` (housekeeping
   only -- clears BuildKit's local build-record history, not image layer cache; failure here doesn't
   fail test setup).
2. Starts a `postgres:16` container on a throwaway network with alias `postgres`, then
   `CREATE DATABASE cms_backoffice; cms_consumer;` — `PostgreSqlBuilder.WithDatabase` only creates
   the first one, and the other two `DbContext`s each own a separate database.
3. Applies all three migrations by shelling out to `dotnet restore` + `dotnet ef database update`
   **from the host** (a fresh checkout has no `project.assets.json`, and `ef` does not restore
   implicitly — it fails with a misleading `NETSDK1004` instead).
4. Executes `tests/E2ESeedData/*.sql` over raw `NpgsqlConnection`s, **one per target database**.
5. Starts one container per API image on the shared network, waiting on an HTTP readiness path.
6. Acquires a partner token, an admin token, and registers + logs in a fresh random consumer,
   exposing all three plus three `HttpClient`s to tests.

`DisposeAsync` removes every container, the network, **and every image the run touched** — including
disposing Testcontainers' own Ryuk reaper container directly rather than waiting out its
disconnect-detection (observed at ~60s on a dev machine).

**Two connection strings, for two different callers, and they are not interchangeable:**
`PostgresConnectionString()` uses `postgres:5432` (the network alias + container port) and is read
by code running *inside* the API containers; `HostConnectionString()` uses
`Hostname` + `GetMappedPublicPort(...)` and is used by the host-side migration/seed steps that run
in the test process and cannot resolve the alias. Postgres publishes to a **random** free host port,
so nothing can collide with the dev Compose stack or a native local Postgres.

**`FunctionTestFixture`** (collection `"FunctionTest"` — deliberately *not* `"E2E"`, so it doesn't
queue behind image builds) starts **only** Postgres and wires a bare `ServiceCollection` with the
same registrations `BackOffice.WebApi`'s `Program.cs` makes, minus controllers/Swagger/JWT/CORS/
Hangfire. A test can then resolve `NDISSupportCatalogueImportProcessor` and call `ProcessAsync(importId)`
in-process, exercising real EF Core/Postgres behaviour without HTTP or Hangfire. `IHttpContextAccessor.HttpContext`
stays null throughout — the same "no current user" condition a real Hangfire job runs under, which
`BaseUnitOfWork.SaveChangesAsync`'s `TryGetCurrentUser()` already tolerates (§3.6).

**This fixture is the sole reason the project has `ProjectReference`s** (`BusinessCommands` +
`BackOffice.Security`, the latter explicitly since `BusinessCommands` doesn't depend on it).
Everything else in the project talks to the APIs purely over HTTP and must never reference
application code — keep new HTTP-level tests that way.

It now wires **both** identity sides — three databases (`cms_blazor_direct`,
`cms_backoffice_direct`, `cms_consumer_direct`), both `AddPostgresDataExecutionQueries<T>`
registrations, both `IIdentityContext<T>`s, both job classes
(`NDISSupportCatalogueImportProcessor`, `EstimationExportProcessor`), the Puppeteer renderer, and
`IConsumerPasswordResetService`.

The two **outbound** integrations are replaced by fakes, since a bare `ServiceCollection` has no
web host (so no real `IHubContext`) and a test must never send real mail:

| Fixture property | Replaces | Lookup |
| --- | --- | --- |
| `ExportNotifier` (`FakeEstimationExportNotifier`) | `IEstimationExportNotifier` | `LastFor(estimationId)` |
| `EmailSender` (`FakeEmailSender`) | `IEmailSender` | `LastEmailTo(email)` |

`FakeEmailSender` is what makes the OTP flows testable at all: `E2EFixture` cannot intercept email,
so at HTTP level only the rejection paths (wrong code, garbage token) are reachable, and the
success path has to be a function test. Both fakes are singletons accumulating for the whole run —
always look up by key, never by index.

The binding constraint on what can be function-tested is unchanged: with no `HttpContext`,
**both** `BackOfficeIdentityContext` and `ConsumerIdentityContext` throw on `CurrentUser`.
`EstimationExportProcessor` is testable because it never reads it (only `SaveChangesAsync`'s audit
stamping does, and that already tolerates "no user"); most `Estimations` *handlers* do read it, and
belong in an HTTP-level test instead.

Run just this collection with
`dotnet test tests/CmsBlazor.E2E.Tests --filter "FullyQualifiedName~FunctionTests"` — xUnit only
instantiates a collection fixture when one of its tests runs, so this starts Postgres alone and
never touches the API images. The `e2e-function-test` skill covers writing one.

### 9.2 Seed data (`tests/E2ESeedData/`)

Holds only SQL that seeds E2E fixture data: a BackOffice admin, the `e2e-tests` partner, and a
support category. Raw `INSERT`s bypass `BaseUnitOfWork`/`IAuditable` stamping entirely, so they must
satisfy the migration's constraints by hand: schema-qualified PascalCase quoted identifiers, explicit
`Id`/`CreatedDate`, enum columns as their **member name** string (§3.2), and `ON CONFLICT DO NOTHING`
for idempotence. See the `e2e-endpoint-test` skill for the full procedure.

### 9.3 `CmsBlazor.BackOffice.WebUI.Tests`

bUnit renders a component's real render tree and event handlers with no browser, SignalR, or Docker —
`JSInterop.Mode = Loose`, `AddTestAuthorization()` for the auth cascade, and a recording
`HttpMessageHandler` in place of a live `BackOfficeApiClient`. This is currently the only automated
coverage of the WebUI layer, and the only place a UI→API contract assumption is checked at all (§8).

---

## 10. Local orchestration (Docker Compose)

`docker-compose.yml` at the repo root runs the full stack: Postgres, a one-shot migration job, the
3 APIs, and the 2 WebUIs.

| Service | Host port | Notes |
| --- | --- | --- |
| `postgres` | **5433** → 5432 | 5433 deliberately, to avoid colliding with a native local Postgres |
| `migrate` | — | one-shot; runs to completion then exits |
| `backoffice-api` | 5290 → 8080 | |
| `publicsite-api` | 5291 → 8080 | |
| `identity-api` | 5292 → 8080 | |
| `publicsite-webui` | 5063 → 8080 | |
| `backoffice-webui` | 5064 → 8080 | note: **5064**, not the 5083 its `launchSettings.json` uses for `dotnet run` |

**Migrations run in exactly one place.** The `migrate` service (`docker/migrate/`) builds a
self-contained `dotnet ef migrations bundle` executable per database and runs all three once; the
API services gate startup on it with `depends_on: condition: service_completed_successfully`. No API
container migrates itself, so there is never more than one process migrating a given database and
therefore no concurrent-migration race to retry against — `run-migrations.sh` uses `set -e` and fails
loudly rather than masking a real failure behind a retry loop. The final image needs only the ASP.NET
runtime, never the SDK or `dotnet-ef`. It installs `libgssapi-krb5-2` purely to silence Npgsql's
GSSAPI probe, whose "cannot open shared object file" noise otherwise reads like a real failure in a
migration job's output.

**The WebUI containers address the APIs by Compose service name over the internal network**
(`http://identity-api:8080`), not the host-published ports — `CmsApi__IdentityBaseUrl` etc. are
overridden per service in the Compose file for exactly this reason.

Because Postgres is on 5433, host-side `dotnet ef` against this stack needs an explicit
`--connection` override; the design-time factories' hardcoded `localhost:5432` targets a *native*
local Postgres instead. The `run-cmsblazor` skill wraps build → up → migrate → smoke-test.

## 11. Deployment (Azure Pipelines → Azure Container Apps)

`azure-pipelines.yml` has two stages. **Build** builds every service in `docker-compose.yml` with the
`docker-compose.ci.yml` overlay (registry-qualified names) and pushes
`<ACR>/<imageRepository>/<service>:<Build.BuildId>`. **Deploy** (main only; a deployment job on the
`cmsblazor-production` Environment, whose Approvals check is the gate) targets Container Apps that
**already exist** — one per project plus a migration Container Apps Job, named by pipeline variables
— and runs `pipelines/deploy-container-apps.sh` three times through the step template
`pipelines/deploy-container-apps.yml`:

1. `check` — each app and the job exist in the resource group, hold a registry login for the ACR,
   and run a single container; any failure stops the run before anything changes.
2. `migrate` — `az containerapp job update --image <migrate>`, `job start`, polled until `Succeeded`.
3. `apps` — `az containerapp update --image` per app, identity/backoffice/publicsite APIs before the
   two WebUIs, each waited on until its latest revision is `Running` (single revision mode keeps the
   previous revision serving until then, so a revision that can't start fails the deploy without an
   outage).

Only images change: settings, secrets, ingress, scale and registry login are the apps' own, managed in
Azure. Every app sits behind the Container Apps ingress (TLS ends there, so each needs
`ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`) and runs exactly one replica — Hangfire servers in the two
APIs, and Data Protection keys not shared between replicas.
