---
name: e2e-endpoint-test
description: Add one E2E test case for a specific controller endpoint, backed by fixture data seeded from a dedicated SQL script rather than created via API calls inside the test. Use when asked to add/write an E2E test for an endpoint, especially one that reads/lists/filters existing data rather than round-tripping data it creates itself.
---

Adds exactly one new `[Fact]` covering one endpoint in
`tests/CmsBlazor.E2E.Tests`, with the data that endpoint reads pre-loaded by a
new SQL script executed once when `E2EFixture` starts up -- not created by
API calls inside the test body. All paths below are relative to the repo root.

> **Every endpoint must be covered by an E2E test, and adding or modifying an
> endpoint includes its test in the same change** (see copilot-instructions).
> Coverage means some `[Fact]` issues a real HTTP request to that method+route
> and asserts on the response -- *not* one fact per endpoint. For a plain CRUD
> action the cheaper option is usually to extend the controller's existing
> round-trip fact rather than run this skill; reach for a dedicated fact (and
> this skill) when the case needs its own fixture data or asserts a distinct
> behaviour. There is no CI, so nothing catches a missing test for you.

## When to use this vs. a normal CRUD test

Most existing E2E tests (see `tests/CmsBlazor.E2E.Tests/BackOffice/PagesControllerTests.cs`,
`UsersControllerTests.cs`, etc.) create the row they need via the API at the
top of the test, then delete it at the end -- that's the right shape for
create/update/delete round trips, and needs no seed script.

This skill is about `E2EFixture` (xunit collection `"E2E"`) — the full stack, hit
over HTTP. If what you actually want to test is a **handler, background job, or
persistence behaviour directly against real Postgres**, with no API container or
HTTP involved, use the **`e2e-function-test`** skill instead — it covers
`FunctionTestFixture` / `[Collection("FunctionTest")]`, which starts Postgres only
and resolves the class under test from a bare `ServiceCollection`.

That fixture is the **only** context in this project allowed to reference
application code; an HTTP-level test asserts against returned JSON and nothing
else, regardless of the two `ProjectReference`s the `.csproj` carries for that
fixture's sake.

Use **this** skill instead when the endpoint under test is a **read** (get by
id/slug, list, filter, a query with business rules over pre-existing rows) and
you want to assert against data that looks like real reference data rather
than a row the test just built and immediately knows the shape of -- e.g. "the
NDIS catalogue already has category 15 with these three items, does the
filter endpoint return the right two." Seeding via SQL also lets the test
data model edge cases that are awkward to construct through the create API
(specific historical dates, a soft-deleted row, a value that predates a
business rule change).

## Workflow

### 1. Identify the endpoint

Note down, from the controller:

- HTTP method + route (`api/<controller>/v1[...]`).
- Which host it's on -- `BackOffice.WebApi`, `PublicSite.WebApi`, or
  `Identity.WebApi` (determines which `tests/CmsBlazor.E2E.Tests/<Host>/`
  subfolder and which `_fx.<Host>Api` `HttpClient` the test uses).
- Auth requirement -- `_fx.AdminAccessToken` (BackOffice),
  `_fx.ConsumerAccessToken` (PublicSite), or none/`_fx.PartnerAccessToken`
  (Identity). See `CLAUDE.md`'s "Two auth systems" section if unsure.
- The entity/entities the endpoint reads, and which of the 3 Postgres
  databases they live in (see the table below) -- this decides which
  connection the seed script needs.

| Database | Owning project | Schema | Example tables |
|---|---|---|---|
| `cms_blazor` | `Database.Cms` | `cms` | `Pages`, `SupportCategories`, `RegistrationGroups`, `SupportItems`, `SupportItemPrices`, `Files`, `Estimations`, `SupportCatalogueImports`, and every money table (`Transactions*`, `PaymentMethods`, `Budgets`, `Credits`, the product catalogue) |
| `cms_backoffice` | `Database.BackOfficeIdentity` | `backoffice` | `AspNetUsers`, `AspNetRoles`, `Partners` |
| `cms_consumer` | `Database.ConsumerIdentity` | `consumer` | Consumers/`AspNetUsers` for PublicSite -- note `ConsumersController` lives on `BackOffice.WebApi`, but the entity it manages is in *this* database, not `cms_backoffice` -- don't assume a table lives in the DB matching whichever API surface exposes it |

Find the exact table name and columns from the entity class under
`src/CmsBlazor.Database.*/Entities/*.cs` (e.g. `SupportCategoryEntity.cs`) --
don't guess column names from the JSON DTO, they don't always match 1:1.

### 2. Write the seed script

Create `tests/E2ESeedData/seed-<feature>.sql`, mirroring
`tests/E2ESeedData/seed-backoffice-admin.sql` and `seed-e2e-partner.sql` --
this folder holds **only** SQL read by `E2EFixture.SeedDatabaseAsync`, nothing
else. Don't put dev/demo seeding or one-off partner generation here; a partner
is generated by the `generate-partner-sql` skill, and there is currently no
general-purpose seeding location in this repo (create one deliberately if you
need it -- don't quietly repurpose this folder).

- **Schema-qualify every table**: `INSERT INTO cms."SupportCategories" (...)`
  -- the double-quoted, PascalCase identifiers matter (Postgres folds
  unquoted identifiers to lowercase, which won't match EF's generated names).
- **Every `BaseEntity` row needs `"Id"` (a real `Guid`, hardcode a fixed
  literal you can reference later -- don't rely on `gen_random_uuid()` for
  anything the test needs to look up afterwards), `"CreatedDate"` (`now()` is
  fine), and `"CreatedBy"`/`"ModifiedDate"`/`"ModifiedBy"` (nullable --
  `NULL` is fine).** Add `"IsDeleted"`/`"DeletedAt"`/`"DeletedBy"` if the
  entity is `ISoftDeletable`.
- **Enum-typed columns are stored as the member's string name, not its `int`
  value** (`DbContextExtensions.ApplyEnumToStringConversions()`, see
  `CLAUDE.md`) -- insert `'Published'`, not `1`.
- **Idempotent by design**: `ON CONFLICT ("<NaturalOrUniqueKeyColumn>") DO
  NOTHING;` on whatever column has a unique constraint (a natural key like
  `SupportCategoryNumber`, or a slug/email). If the row has FK children you
  also insert in the same script (mirrors `seed-backoffice-admin.sql`'s
  role/user/user-role sequence), add a comment noting that re-running against
  an already-seeded DB only works if every statement in the chain either
  no-ops together or fails loudly -- don't let it silently link a new child
  row to an old parent row.
- Use realistic values, not `"test1"`/`"foo"` -- future readers (and anyone
  extending the test) should be able to tell what real-world case this row
  represents from the data alone.

### 3. Wire the script into `E2EFixture`

Open `tests/CmsBlazor.E2E.Tests/Infrastructure/E2EFixture.cs` and extend
`SeedDatabaseAsync` (near the bottom of the file). It already reads+executes
two files from `tests/E2ESeedData/` (via `Path.Combine(repoRoot, "tests",
"E2ESeedData", "<file>.sql")`) against `cms_backoffice` via
`HostConnectionString("cms_backoffice")` -- add your new file the same way,
but **point the `NpgsqlConnection` at
whichever database your table actually lives in** (see the table in step 1);
don't assume it's `cms_backoffice` just because the existing two scripts are.
If your script targets a database no existing seed call already opens a
connection to, open a new `NpgsqlConnection(HostConnectionString("cms_blazor"))`
(or `"cms_consumer"`) alongside the existing one -- don't repurpose the
`cms_backoffice` connection for a different database.

This runs once, in `InitializeAsync`, before any test in the collection --
the seeded rows are effectively shared read-only fixtures for every test
class in the `"E2E"` collection for that run, torn down along with the whole
Postgres container in `DisposeAsync`. Because the DB starts empty on every
run (a fresh Testcontainers Postgres each time, not a persistent dev DB),
the `ON CONFLICT DO NOTHING` guard is about safety/consistency, not about an
actual pre-existing row surviving between runs.

### 4. Write the test

Add the `[Fact]` to the matching per-controller file under
`tests/CmsBlazor.E2E.Tests/<Host>/<Controller>ControllerTests.cs` (create the
file if this controller has no test file yet -- copy the shape of a sibling
in the same folder: `[Collection("E2E")]`, a constructor taking `E2EFixture
fixture`, a private `SendAsync`/`ReadDataAsync` helper, DTOs as `internal
sealed class` at the bottom of the file). Reference the seeded row by its
known business key (the value from your `ON CONFLICT` column), not by
guessing an `Id` -- e.g. `GET /api/supportcategories/v1?searchTerm=...` and
assert the response contains the row with that category number.

If the DTO you need is only used to read a prerequisite you don't otherwise
assert on, reuse `Infrastructure.IdDto` instead of declaring a new one --
check `Infrastructure/ApiEnvelope.cs` first, and watch for name collisions
with DTOs already declared elsewhere in the same namespace (every file in
`BackOffice/`, `PublicSite/`, or `Identity/` shares one namespace).

### 5. Verify

```bash
dotnet build tests/CmsBlazor.E2E.Tests/CmsBlazor.E2E.Tests.csproj
dotnet format analyzers tests/CmsBlazor.E2E.Tests/CmsBlazor.E2E.Tests.csproj --diagnostics IDE0005 --verify-no-changes
dotnet test tests/CmsBlazor.E2E.Tests/CmsBlazor.E2E.Tests.csproj
```

`dotnet test` alone builds the 3 API images if missing, starts postgres + all
3 API containers on a shared Docker network, seeds the DB (including your new
script), runs every test, then removes every container, network, and image it
touched -- no separate setup/teardown step needed. Confirm cleanup actually
happened:

```bash
docker images --format "{{.Repository}}:{{.Tag}}"
docker ps -a --format "{{.Names}} {{.Status}}"
docker network ls --format "{{.Name}}"
```

All three should show nothing but Docker's own `bridge`/`host`/`none`
networks and no leftover images/containers.

## Gotchas

- **Don't seed data your test then also creates via the API with an
  overlapping natural key** -- e.g. don't seed `SupportCategoryNumber = 15`
  in SQL and also `POST` a category with that same number in another test in
  the same run; the second one will fail with a unique-constraint violation
  since both run against the same Postgres instance for the whole collection.
- **A raw SQL `INSERT` bypasses `BaseUnitOfWork`/`IAuditable` stamping
  entirely** -- there's no handler enforcing invariants the way the real API
  does, so it's on you to insert values that satisfy the same NOT NULL/FK/
  unique constraints the entity's migration defines. If in doubt, read the
  migration in `src/CmsBlazor.Database.*/Migrations/*.cs` for the exact
  column list and constraints, not just the entity class.
- **`Testcontainers.PostgreSql`'s `ExecScriptAsync`** (used earlier in
  `InitializeAsync` to create the `cms_backoffice`/`cms_consumer` databases)
  is a different mechanism from `SeedDatabaseAsync`'s raw `NpgsqlConnection` --
  don't conflate them. Your seed script goes through `SeedDatabaseAsync`,
  which runs after migrations (so the target tables already exist).

## Reading response JSON

API responses **omit null properties** (`JsonIgnoreCondition.WhenWritingNull` on every WebApi), so
a field that is null isn't in the JSON at all. Deserialize into a DTO where you can (a missing
property keeps its default). With a `JsonElement`, read an optional field with
`TryGetProperty` — `GetProperty` throws `KeyNotFoundException` on a null field — and assert that a
field is null as `Assert.False(element.TryGetProperty("field", out _))`.

An **error** body is a standard ValidationProblemDetails, read with `ApiProblem.ReadAsync(response)`
(`Infrastructure/ApiEnvelope.cs`): `Errors` is keyed by field for an annotation failure (`Errors["Code"]`),
otherwise by the error code (`Errors["NotFound"]`, `Errors["ValidationFailed"]`) or, for a bare 401/403,
`"Unauthorized"`/`"Forbidden"`; `Messages` joins them all. Never read `message`/`errorCode` off a failure.

Every **list** answers a page: read it with `PaginatedData<T>.ReadAsync(response)` (`Items`,
`TotalCount`, `TotalFilteredCount`). Pages are at least 25 rows and other facts create rows too, so
a fact looking for its own row asks for `?pageSize=500` (or narrows with `searchTerm`/a filter).
