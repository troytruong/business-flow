# CLAUDE.md

Rules for working in this repository: the **architecture**, what to **do**, and what **not** to do.
How any individual feature is implemented lives in its own skill under `.claude/skills/` — see the
[feature → skill index](#feature--skill-index). Load the matching skill before changing a feature.

Companion docs, still authoritative for depth: [Architecture.md](Architecture.md) (full map, DB
design, token flow) and [.github/copilot-instructions.md](.github/copilot-instructions.md)
(naming table and detailed coding rules — they apply to Claude too).

---

## 1. Architecture

### What it is

**CmsBlazor** — a headless CMS + NDIS pricing/estimation tool, with a credit-based payment model
(consumers pay credits for estimations; credits are sold for money), on **.NET 10.0**. Solution file is
**`CmsBlazor.slnx`** (XML format, not `.sln`). **21 projects**: 17 back-end + 2 Blazor front-ends
under `src/`, 2 test projects under `tests/`.

### Projects by layer

| Layer | Projects | Responsibility |
| --- | --- | --- |
| Foundation | `Core` | Base entity/handler/response/execution abstractions, EF extensions (enum→string, soft-delete filter, changed-tracking), embedded seed SQL. References nothing. |
| Persistence | `Database.Cms`, `Database.BackOfficeIdentity`, `Database.ConsumerIdentity` | One `DbContext` + entities + migrations per database. |
| Security | `Security` (shared), `BackOffice.Security`, `PublicSite.Security` | JWT token services, `Cms*AuthorizeAttribute`s, partner (RS256) auth, identity contexts, consumer OTP services. |
| Data access | `DataExecutionQueries` | `*Execution` → `*Repository` → `*UnitOfWork` per entity, split into `BackOffices/` and `PublicSites/` implementations. |
| Application | `BusinessCommands` | MediatR CQRS handlers, one folder per feature under `BackOffice/` or `PublicSite/`; Hangfire job classes. |
| Hosts | `BackOffice.WebApi`, `PublicSite.WebApi`, `Identity.WebApi` | Thin controllers + DI wiring. Three independent API surfaces. |
| Leaf services | `Storage`, `Integration.HangFireProvider`, `Integration.PuppeteerPdf`, `Integration.SignalR`, `Integration.Smtp` | One interface each over a vendor SDK; **no project references**. |
| Front-ends | `BackOffice.WebUI`, `PublicSite.WebUI` | Blazor Web Apps (Interactive Server). **Zero project references** — HTTP clients of the APIs, like any third party. |
| Tests | `tests/CmsBlazor.E2E.Tests`, `tests/CmsBlazor.BackOffice.WebUI.Tests` | Testcontainers E2E + in-process function tests; bUnit component tests. |

### Dependency direction (the only legal flow)

```
Core → Database.* → Security → BackOffice.Security / PublicSite.Security → DataExecutionQueries → BusinessCommands → BackOffice.WebApi / PublicSite.WebApi
```

- `Storage` and `Integration.*` are leaves, referenced from above (`BusinessCommands`, hosts;
  `PublicSite.Security` → `Integration.Smtp`).
- `Identity.WebApi` deliberately **bypasses** `DataExecutionQueries`/`BusinessCommands`: it talks to
  the two identity `DbContext`s and the `*.Security` services directly (auth infrastructure, not
  CQRS).
- `BusinessCommands` references both `*.Security` projects (for role enums and identity contexts).

### Surfaces, databases, request path

| Host | Serves | Auth gate | Default port (http/https) |
| --- | --- | --- | --- |
| `BackOffice.WebApi` | Admin/editorial CQRS features, the product catalogue, transactions/credit sales, budgets, campaigns | class-level `[CmsBackOfficeAuthorize(roles…)]` on every controller (`Budgets`: no roles at class level, Admin per action) | 5290 / 7065 |
| `PublicSite.WebApi` | Consumer features (NDIS catalogue browse, estimations, profile, credits, prices, own payment methods) | class-level `[CmsPublicSiteAuthorize]`; `[AllowAnonymous]` only on `Pages` and the estimation-sharing decline action | 5291 / 7060 |
| `Identity.WebApi` | Token issuance, register/login, password flows, partner tokens | **per action**: `[CmsPartnerAuthorize(scope)]` or `[Cms*Authorize]` | 5292 / 7066 |

| Database | `DbContext` (project) | Connection key | Holds |
| --- | --- | --- | --- |
| `cms_blazor` | `CmsDbContext` (`Database.Cms`) | `PostgresConnection` | Pages, files, NDIS catalogue, estimations, **every money table** (product catalogue, transactions, payment methods, budgets, consumer credits), **Hangfire job storage** |
| `cms_backoffice` (schema `backoffice`) | `BackOfficeIdentityDbContext` | `BackOfficeIdentityConnection` | Admin users/roles, partners |
| `cms_consumer` (schema `consumer`) | `ConsumerIdentityDbContext` | `ConsumerIdentityConnection` | Consumers/roles, OTPs, consents |

Cross-database links are **copied values, never FKs** (e.g. an estimation stores `ConsumerId`/name/
email, not a relationship to `cms_consumer`; a transaction party is `(id, PartyType)` plus a
name snapshot).

Request path in the two CQRS hosts:
`Controller → IMediator.Send → *Handler (BaseHandler/BasePaginatedHandler) → I*UnitOfWork.ExecuteInTransactionAsync → I*Repository → *Execution (BaseDataExecution) → DbContext`.
MediatR is **namespace-filtered** per host (`BusinessCommands.BackOffice` vs `.PublicSite`).
Auditing is stamped in `BaseUnitOfWork.SaveChangesAsync`; unhandled exceptions go to the global
`CmsExceptionFilterAttribute`.

### Two auth systems

- **User auth** — HS256 JWT, isolated per domain (own SecretKey/Issuer/Audience). Enforced only by
  `Cms{BackOffice|PublicSite}AuthorizeAttribute`; **there is no global authorize filter**. Role
  names come from `BackOfficeRoles` / `ConsumerRoles`.
- **Partner (machine-to-machine) auth** — RS256, a separate layer. Each `PartnerEntity` row has its
  own RSA keypair; `[CmsPartnerAuthorize("scope")]` needs a scope claim **and** the `X-Scope`
  header. It gates Identity's otherwise-anonymous register/login/password actions. The two WebUIs
  are partners themselves.

### Money model

All in `cms_blazor`, so every movement is **one `ICmsUnitOfWork` transaction** (all money
repositories hang off `ICmsUnitOfWork`):

- **Budgets** — each back-office account's money, one balance per real currency it holds.
  Grows only by the owner's own deposit (confirmed by an admin).
- **Consumer credits** — one balance per consumer, in the internal `CREDIT` currency.
- **Product catalogue** — currencies (exactly one internal: `CREDIT`), unit types, product types,
  attributes, products, variants, per-currency variant prices. Two things are sold: `ESTIMATION`
  (paid in credits) and `CREDIT` (paid in money).
- **Transactions** — the only thing that moves a balance. Created `Pending` holding the payer's
  price (`Reserved`), then `Completed` (settles both sides) or `Cancelled` (releases);
  an estimation purchase is created directly `Completed`. Every balance has an append-only ledger
  whose rows require a `TransactionId`.

```
outside money     ── owner deposit ───────▶ admin budget (AUD/USD…)
admin budget      ── credit sale ─────────▶ consumer credits
admin budget      ── campaign reward ─────▶ consumer credits (a Reward transaction; the seeded
                                             WELCOME campaign gives every new consumer 200)
consumer's money  ── credit purchase ─────▶ consumer credits
consumer credits  ── estimation purchase ─▶ consumed (no recipient)
```

### Background work

Hangfire, job storage in `cms_blazor`. Two hosts run servers, **split by named queue**:
`BackOffice.WebApi` → `"default"` (`NDISSupportCatalogueImportProcessor`, and the recurring
`CampaignProcessor` — every minute on `Campaigns:ProcessorCron`, `never` to switch it off);
`PublicSite.WebApi` → `"estimation-export"`, `"estimation-invite"`
(`EstimationExportProcessor`, `EstimationSharingInviteProcessor`). Jobs have no `HttpContext`.

### Integrations

| Project | Interface | Registered in |
| --- | --- | --- |
| `Storage` | `IFileStorageService` (Azure Blob or local FS, chosen by `FileStorage:StorageProvider`) | BackOffice.WebApi, PublicSite.WebApi |
| `Integration.HangFireProvider` | `IHangFireService` | BackOffice.WebApi |
| `Integration.PuppeteerPdf` | `IHtmlToPdfRenderer` (singleton headless Chromium) | PublicSite.WebApi |
| `Integration.SignalR` | `IEstimationExportNotifier`, `IEstimationSharingInviteNotifier` (one hub, `/hubs/estimation-export`) | PublicSite.WebApi |
| `Integration.Smtp` | `IEmailSender` (MailKit; Mailpit in dev) | all three WebApis |

### Feature → skill index

| Feature / concern | Skill |
| --- | --- |
| Adding any new CQRS feature (mirrors `Pages`, the reference feature) | `add-cqrs-feature` |
| EF migrations, seed-by-migration, the three databases | `ef-migrations` |
| User JWT auth, `Cms*Authorize`, refresh/revoke, Identity controllers | `identity-auth` |
| Partner machine-to-machine auth + `Partners` admin feature | `partners` (row generation: `generate-partner-sql`) |
| BackOffice admin `Users` + roles | `backoffice-users` |
| `Consumers` admin + PublicSite `ConsumerProfile` | `consumers` |
| Consumer password flows (forgot / change / admin reset) | `consumer-password-flows` |
| Registration email-OTP verification | `consumer-registration-verification` |
| Consumer consents + history | `consumer-consents` |
| Money pipeline: transactions, holds/settlement, ledgers, payment methods | `transactions-payment-methods` |
| Product catalogue, "on sale", estimation purchases, credit sales | `product-catalogue` |
| Back-office budgets (money per currency, deposits) | `budgets` |
| Campaigns: rules, conditions, reward events, per-trigger `ICampaignTrigger`s, the engine, reward payouts | `campaigns` |
| Implementing a new `CampaignTriggerType` (its `ICampaignTrigger`, condition fields, recording/discovery) | `add-campaign-trigger` |
| Consumer credits (balance, ledger, buy credits) | `consumer-credits` |
| `Files` + `IFileStorageService` providers | `files-storage` |
| NDIS support catalogue CRUD, PublicSite browse, bulk import | `ndis-catalogue` |
| Estimations (aggregate, paid creation, owner scope, sharing/invite/decline) | `estimations` |
| Estimation PDF export pipeline + SignalR push | `estimation-pdf-export` |
| Hangfire jobs + `HangFireJobs` admin feature | `hangfire-background-jobs` |
| The two Blazor front-ends | `blazor-webui` |
| Writing an E2E HTTP test / in-process function test | `e2e-endpoint-test` / `e2e-function-test` |
| Running the Docker stack (full verify / quick rebuild) | `run-cmsblazor` / `up-cmsblazor` |

---

## 2. Things to do

**Structure**
- Respect the dependency direction above on every `ProjectReference` you add.
- Mirror an existing sibling feature (default: `Pages`) — same folder layout
  (`CommandHandlers`, `QueryHandlers`, `Interfaces/{Commands,Queries}`, `Models/{Requests,Responses,Enums}`,
  `Validations`, `QueryExtensions`, `BackgroundJobs`), naming, and base classes.
- Page **every endpoint that returns a list**, the way `Pages` does: a
  `SearchCriteria<X>Request : BasePaginatedSearchCriteria<<X>SortByField>` bound `[FromQuery]`
  (`pageNumber`, `pageSize` — at least 25 —, `searchTerm`, `sortByField`/`sortDirection`, date ranges,
  plus the list's own filters; its constructor sets the list's natural default order, since the base
  default `ModifiedDate` is null on append-only rows), a `BasePaginatedHandler` (scope the base
  queryable first → count → `BuildQueryWithSearchCriteria` in the feature's `QueryExtensions/` →
  count again → `ApplyOrderBy` → `QueryByPaging` → project) and a `<X>PaginatedResponse :
  BasePaginatedResponse<<X>ItemResult, …>`, whose items are `BaseItemResult`s. Never answer a bare
  `List<T>`. Only `HangFireJobs`' two lists (Hangfire's own storage, string ids) are exempt.
- Keep controllers thin: build a `*Command`/`*Query` record, `_mediator.Send(...)`, return
  `result.ToActionResult()`. Route convention `api/[controller]/v1` (Identity auth: `api/{domain}/auth`).
- Make concrete repositories, units of work, responses, item results and identity contexts
  `sealed`; make commands/queries `record`s implementing `IRequest<TResponse>`.
- Give every entity its full chain: `I*Execution`/`*Execution` → `I*Repository` → `BackOffices/`
  (and `PublicSites/` if both surfaces read it) repository → property on the unit of work →
  registration in `AddPostgresDataExecutionQueries<T>` for both identity types.
- Put queryables in one of two `QueryExtensions/` folders, by how general they are:
  - **common to every entity** (generic over `TEntity`: `QueryById`, `QueryByPaging`,
    `BuildQueryWithBaseSearchCriteria`, `ApplyOrderBy`) → `DataExecutionQueries/ExecutionQueries/QueryExtensions/`
    — and nothing entity-specific there;
  - **one entity's own detail** (filters, includes, `ToItemResultQueryable` projections) → the
    feature's `QueryExtensions/` folder in `BusinessCommands` (namespace `…<Feature>.QueryExtensions`).
  Both hold **`IQueryable` → `IQueryable` extension methods only**: `this IQueryable<T>` in,
  `IQueryable<…>` out (extra `IQueryable` arguments for lookups are fine); the handler executes them
  (`ToListAsync`, `FirstOrDefaultAsync`, `ToResponseAsync(queryable)`). Everything else has its own
  home: validation → `Validations/`, template renderers → `Templates/`, in-memory mapping →
  `Models/Responses/DTOs/Transformations/`.
- Put **functions shared by more than one feature** in the `Extensions/` folder outside every
  feature (`BusinessCommands/Extensions/`, namespace `CmsBlazor.BusinessCommands.Extensions`) — the
  text rules (`StringExtensions`: `NormalizeCode`, `GenerateSlug`, `RequireText`),
  `ExceptionExtensions`, `AsUtc`. A feature folder holds only what that feature uses; when a second
  feature needs one of its functions, move it there.
- Put **shared functions that work through repositories** in `DataExecutionQueries/Repositories/Extensions/`
  (namespace `CmsBlazor.DataExecutionQueries.Repositories.Extensions`): extension methods whose
  `this` is a repository (`this IBudgetRepository<TUserIdentity> budgets`, generic over the identity
  type so both surfaces share them), taking any other repository they write as an argument — **never
  the unit of work**, and never saving (the caller saves): `PartyLedgerExtensions`,
  `CatalogueExtensions` (`OnSale`, `FindSellableAsync`, `LedgerMovementAsync`), `CreditSaleExtensions`.
- Split data access in two: **common logic → DataExecutions, detail logic → the entity's own
  repository.** Operations every entity shares (`AddAsync`, `AddRelatedAsync`, the audit-stamping
  conditional `ExecuteUpdateAsync`, removes/deletes) live once in `BaseDataExecution`, so each
  `*Execution` stays empty. Logic specific to one entity — writes, conditional updates, multi-step
  reads that can't be one queryable — is that entity's repository's own: declared on `I*Repository`
  and implemented in each concrete repository (`BackOffices/` and `PublicSites/`), built on those
  common operations (`_dataExecution`, `Query`). `BaseRepository` is the only repository base class
  — no per-entity bases. It acts on its entity and the rows that belong to it (e.g. a rule's conditions), returns
  entities or plain data — never `*ItemResult`s (`DataExecutionQueries` can't see `BusinessCommands`)
  — and never saves: the caller saves through the unit of work.
- Do multi-table writes inside one `ExecuteInTransactionAsync`; validate (and reject) **before**
  opening the transaction.

**Validation** — two layers, both before the handler runs; a handler only does the work
- Check a request's **shape** with annotations on its request model (or on the action parameter
  for a route/query value): DataAnnotations (`Range`, `AllowedValues`, `DeniedValues`,
  `EnumDataType`) and `Core/Attributes/Validations` (`RequiredText`, `OptionalText`, `Code`,
  `RequiredId`, `PositiveWholeNumber`, `Positive`, `NotNegative`, `NotEmptyList`, `PasswordPolicy`,
  `UploadedFile`), plus `IValidatableObject` for cross-field rules (a rule that needs a DI service
  reads it from the `ValidationContext`, e.g. `SaveCampaignRuleRequest` → `CampaignTriggerRegistry`).
  Leave out the label of `RequiredText`, `OptionalText`, `Code` and `PasswordPolicy`
  (`LabelledValidationAttribute`s): it defaults to the field's own name — the property, or the
  action parameter — so the message names the field exactly as its `errors` key does
  (`[RequiredText(256)]` → "Name is required."). Pass a label only when it should read differently;
  a friendlier sentence goes in `ErrorMessage` (`[RequiredText(ErrorMessage = "Choose a currency to add.")]`).
  `[ApiController]` rejects with ASP.NET's own ValidationProblemDetails — 400, `errors` keyed by
  field.
- Check anything that needs **data** — exists, unique, owned, in the right status, on sale — in a
  `<Command|Query>ValidationHandler : BaseCommandHandlerDataValidation<TRequest, TResponse>` in
  `Validations/Commands/` or `Validations/Queries/`: private `[CommandDataValidationMethod(order,
  nameof(M))]` methods returning `Response.Ok()` or `Response.Fail(message, <feature error code>)`,
  run in order, first failure wins. `CommandDataValidationBehavior` (in both CQRS hosts'
  `AddMediatR`) finds it by request type — at most one per request — and short-circuits the handler.
- In the handler, load what a validator checked with `FirstAsync` (a comment names the validator),
  and keep **concurrency guards** there — a conditional `ExecuteUpdate`, a unique-index catch, an
  atomic hold: a validator reads before the write and can't make a race lose cleanly.
- Chunk bulk writes to ~50 rows per `ExecuteInTransactionAsync` (see `ndis-catalogue`).
- Enqueue a Hangfire job only **after** the transaction that created its row has committed.
- Give every new job class a `[Queue(...)]` matching its host, and register it in that host's
  `Program.cs`.

**Data**
- Start every entity configuration with `entity.ToTable("<PluralNameWithoutEntitySuffix>")`, using
  proper English plurals.
- Add a new EF migration for every model change, update its `.Designer.cs` and the model snapshot
  together, and verify structural migration work against a **fresh empty database**.
- Put `[JsonConverter(typeof(JsonStringEnumConverter))]` on every new entity-level enum.
- Use `AsNoTracking()` for reads; load **tracked** only when you will mutate and save.
- Projecting with `.Select()` → no `Include`; materializing then mapping in memory → `Include`
  what you read.
- Scope per-consumer reads/writes by owner **first**, and return `NotFound` (not `Forbidden`) on a
  mismatch.

**Money**
- Move any balance **only through a transaction**, inside one `ICmsUnitOfWork.ExecuteInTransactionAsync`
  that also writes the transaction rows and the ledger row(s) carrying its `TransactionId`.
- Change `Balance`/`Reserved` only via `PartyLedgerExtensions` — on `IBudgetRepository` or
  `ICreditRepository` with its history repository (conditional `ExecuteUpdate` on a `LedgerAccount`;
  the caller saves); get each side's figure from `CurrencyRepository.LedgerMovementAsync`.
- Decide status moves with `TransactionStatusTransitions`; make the status change itself a
  conditional update so a concurrent request loses cleanly.
- Resolve what's sold with `VariantPriceRepository.FindSellableAsync(productCode, variantId, currencyCode)`
  by `ProductCodes` constant, and snapshot it onto the transaction (`SellableUnit.SnapshotInto`).
- Treat party/owner ids as `(id, PartyType)`, name them `*Party*`, and snapshot `*PartyFullName`.
- Answer **NotFound** when a caller touches somebody else's payment method.
- Fund E2E consumers through `E2EFixture.FundConsumerAsync` / `RegisterAndLoginConsumerAsync(credits)`,
  and restore any seeded product/price a fact changes in a `finally`.

**API & auth**
- Answer **every error** in `BackOffice.WebApi` and `PublicSite.WebApi` as a standard
  ValidationProblemDetails `{type, title, status, errors, traceId}` — no `errorCode`/`success`/`message`
  on an error. Annotation failures already are one (keyed by field); `ValidationProblemResultFilter`
  (`AddValidationProblemErrors`, an always-run result filter) converts the rest: a failed response
  → keyed by its error code (`"NotFound": [message]`), its message as the title, at the status its
  `ToActionResult()` maps; the exception filter's result the same way (`InternalError`, 520); a
  bare status (`Cms*Authorize`'s 401/403, a `NotFound()`) → keyed by the status name
  (`"Unauthorized"`). Success keeps `{data, success, message}`. Keep the filter on both hosts, and
  map each new error code to a status in its response's `ToActionResult()`.
- Leave null properties out of every response: each WebApi's `AddControllers().AddJsonOptions(...)`
  sets `DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull` — keep it on all three hosts.
  A client reads a missing property as null: give a WebUI DTO field that can be null a nullable
  type with no initializer, and read an optional field in a test with `TryGetProperty`.
- Start new PublicSite controllers at class-level `[CmsPublicSiteAuthorize]`; drop to
  `[AllowAnonymous]` only for deliberately public content, and only per action.
- On Identity auth controllers, put attributes **per action** (`[CmsPartnerAuthorize]` for
  login/register/password-flow actions, `[Cms*Authorize]` for refresh/revoke/change-password).
- Read role/issuer/audience from the role enums and `JwtOptions`; read secrets from configuration.
- Keep `PartnerJwt:PrivateKeyPepper` byte-identical in `BackOffice.WebApi` and `Identity.WebApi`.

**Deployment**
- Ship every project as its own **existing** Azure Container App: `azure-pipelines.yml` builds and
  pushes the images (Build), then Deploy (main only, approval on the `cmsblazor-production`
  Environment) runs `pipelines/deploy-container-apps.sh` — `check` → `migrate` (the existing
  migration Container Apps Job on the new `migrate` image) → `apps` (only each app's image changes).
  The app and job names are pipeline variables.
- When a host gains a setting that differs per environment, configure it on that Container App in
  Azure and list it in README "Deploying to Azure"; a new deployable image needs its own app, a
  variable in `azure-pipelines.yml` and an entry in the script's `APPS`.

**Front-ends**
- When an API contract (route, shape, query param) changes, update the matching WebUI DTO in
  `Models/` and client in `Services/*ApiClient.cs` in the same change.
- Check the sibling WebUI whenever you change one — they are near-mirrors.

**Tests & verification**
- Cover every new or modified endpoint with an E2E test in the same change (one round-trip fact per
  controller is the convention); assert the **new** behaviour; add a negative test for role/owner
  gating. If it can't be driven over HTTP, write a function test and say why.
- Before finishing: `dotnet build CmsBlazor.slnx`, then
  `dotnet format analyzers --diagnostics IDE0005 --verify-no-changes` (unused `using`s are build
  warnings — remove them from every file you touch, pre-existing ones included), then the relevant
  `dotnet test`.
- If you cannot build/test in the current environment, say so explicitly instead of claiming success.

---

## 3. Things not to do

**Layering**
- Don't add an upward or circular `ProjectReference`, and never a `ProjectReference` to either
  `*.WebUI` project.
- Don't put business logic, `DbContext`/repository access, or broad `try/catch` in controllers.
- Don't reference a concrete `DbContext` where `IDbContext` is expected, and don't touch a raw
  `DbContext` from a handler (Identity.WebApi controllers and `*.Security` services are the only
  sanctioned direct users).
- Don't put anything but `IQueryable` → `IQueryable` extension methods in a `QueryExtensions/`
  folder — no `Task`s, no unit-of-work parameters, no validation or rendering — and don't put an
  entity-specific queryable in `DataExecutionQueries`' (generic only) or a generic one in a feature's.
- Don't put a pure query shape (a filter, an include, a projection) on a repository — that's a
  `QueryExtensions/` method the handler executes. Repository functions are for execution; one about
  another aggregate goes on that entity's repository.
- Don't bind a concrete repository's `TDataExecution` to the `I*Execution` interface (the
  `ActivatorUtilities` instantiation fails at runtime).
- Don't add a general `Update` method to executions/repositories — mutate a tracked entity and save.

**Errors**
- Don't build an error body of your own in a controller or filter — return the response's
  `ToActionResult()` (or a bare status) and let `ValidationProblemResultFilter` shape it; and don't
  read an error's `message`/`errorCode` in a client or test — read `ApiProblem` (`errors`, `title`).

**Validation**
- Don't validate inside a handler — no static `*RequestValidations`, no pre-check that returns
  `Fail` before the work; it's an annotation or a validation handler.
- Don't call a handler's `Handle` directly where its validation matters (a function test): send the
  request through `IMediator` so the validation handler runs (`FunctionTestFixture` registers MediatR
  with `CommandDataValidationBehavior`).

**Data**
- Don't hand-edit an already-applied migration; add a new one.
- Don't add per-property `.HasConversion<string>()`/`.HasMaxLength` for enums (applied globally),
  don't filter `IsDeleted` manually (global filter), and don't set audit/soft-delete fields by hand.
- Don't assign `Id = Guid.NewGuid()` in an entity constructor (it's set in `BaseDataExecution.AddAsync`).
- Don't create cross-database foreign keys.
- Don't consolidate the duplicated seed SQL in `src/CmsBlazor.Core/Sql/` and `tests/E2ESeedData/`
  (the money seeds `SeedProductCatalogue`/`SeedBackOfficeAdminFund`/`SeedWelcomeCampaign` ride
  migrations only — don't copy them into `tests/E2ESeedData/` either).

**Money**
- Don't put a money table in an identity database, or split one movement across units of work.
- Don't write `Balance`/`Reserved` with a tracked read-modify-write, and don't load such a row
  tracked and save it in the same request (`ExecuteUpdate` skips audit stamping — set
  `ModifiedDate`/`ModifiedBy` by hand; re-read `BalanceAfter`, never compute it).
- Don't add a manual credit or budget adjustment, admin-to-admin top-ups, or a delete-estimation
  endpoint — all removed/refused by design; a mistaken sale is cancelled while `Pending`.
- Don't compare `TransactionStatus` values by ordinal.
- Don't add a separate purchase/order table — the transaction **is** the purchase record; a new
  sellable thing is a new product/variant, not a new money path.
- Don't FK a transaction to the catalogue, and don't edit a `VariantPrices` row in place (close it
  and open a new one); don't price the `CREDIT` product in credits or convert between currencies.
- Don't use `Budget` as a payment-method type, `CreditPoint` to buy credits, or hard-delete a
  `Budgets` row (removal is a soft delete).
- Don't find a product by `Name` — use `ProductCodes`.

**Auth & security**
- Don't add a class-level `[AllowAnonymous]` to any controller that has protected actions — it
  silently disables `[Cms*Authorize]` for every action (endpoint metadata aggregates).
- Don't hardcode role, issuer, audience or secret strings, and don't add new real secrets to
  `appsettings.json` (existing committed ones are known debt — see Architecture.md §8).
- Don't weaken auth (disabling token validation, widening CORS, new anonymous endpoints) without
  explicit instruction.
- Don't return a partner's `PartnerSignature` outside the create/rotate one-time reveal.
- Don't break the forgot-password enumeration guarantee (steps 1–2 respond identically for unknown
  emails).
- Don't widen the SignalR `access_token` query-string auth beyond the hub path.

**Deployment**
- Don't put a secret in `azure-pipelines.yml` or `pipelines/` — secrets live on the Container Apps.
- Don't raise an app's replicas above one before ASP.NET Data Protection keys are shared, and don't
  roll the apps before the migration job has succeeded (`pipelines/deploy-container-apps.sh` orders it).

**Background work**
- Don't enqueue a job from inside a transaction lambda, and don't omit `[Queue]` on a job class.
- Don't call `IIdentityContext<T>.CurrentUser` in a code path a background job can reach.

**Code style**
- Don't add `?` nullable annotations in the 17 back-end projects (`<Nullable>disable</Nullable>`);
  do use them in the WebUIs and tests (enabled). Check the `.csproj`.
- Don't introduce a new pattern where a base class or convention already covers the case.
- Don't leave unused `using` directives.

**Tests & tooling**
- Don't reference application types from an HTTP-level E2E test (the two `ProjectReference`s exist
  only for `FunctionTestFixture`), and don't put a function test in the `"E2E"` collection.
- Don't bypass email verification in E2E tests — self-registered consumers go through
  `E2EFixture.RegisterConsumerViaEmailVerificationAsync`.
- Don't restructure the WebUI Dockerfiles into the restore-caching split (it silently drops
  `blazor.web.js`).
- Don't hardcode a copy of `PartnerJwt:PrivateKeyPepper` in a new tool or script.
- Don't point `PuppeteerPdf:DownloadPath` (or its default) at the temp folder — OS temp cleanup
  hollows out the downloaded Chrome and every launch crashes.
