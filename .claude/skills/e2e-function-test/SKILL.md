---
name: e2e-function-test
description: Add a function test that calls a handler, background job, or service directly in-process against a real Postgres container, with no HTTP and no API containers. Use when asked to test a MediatR handler, a Hangfire job, an EF Core/persistence behaviour, a transaction/batching detail, or to write a regression test for a data-layer bug — anything where going through a controller would obscure what's being tested.
---

Adds a `[Fact]` under `tests/CmsBlazor.E2E.Tests/<Host>/FunctionTests/` that resolves a class from
DI and calls it **directly**, against a real Postgres database, with no HTTP layer and no API
containers. All paths below are relative to the repo root.

## When to use this vs. `e2e-endpoint-test`

| | `e2e-function-test` (this skill) | `e2e-endpoint-test` |
| --- | --- | --- |
| Fixture / collection | `FunctionTestFixture` / `[Collection("FunctionTest")]` | `E2EFixture` / `[Collection("E2E")]` |
| Starts | Postgres only | Postgres + 3 API containers (builds images if missing) |
| Calls | a resolved C# object, in-process | HTTP against a container |
| Proves | the unit's own EF Core/persistence/transaction behaviour | the whole wired path: routing, auth, MediatR, serialization |
| Startup cost | seconds | minutes on a cold image cache |

Use **this** skill when the thing under test is the logic itself and HTTP would only add noise:

- a **background job** (`SupportCatalogueImportProcessor`) — Hangfire dispatch isn't the subject.
- a **persistence/EF Core behaviour**: FK ordering, change-tracker state, cascade behaviour,
  soft-delete filtering, audit stamping, enum-to-string storage.
- **transaction/batching semantics** — per-batch commits, partial-failure reporting, what survives
  a mid-run failure (see the `SaveChangesBatchSize` rules in copilot-instructions).
- a **regression test for a data-layer bug**. This is what the existing suite was written for: an
  entity created earlier in the same batch and still tracked as `Added` was being flipped to
  `Modified`, so it never got inserted and the next row's FK failed. That is invisible from HTTP —
  the request just 500s — and cheap to pin down here.

Use `e2e-endpoint-test` instead when routing, an authorize attribute, a status-code mapping, model
binding, or the JSON contract is the point.

Both can be right for one feature: `SupportCatalogueImportsControllerTests` covers upload →
enqueue over HTTP, while `SupportCatalogueImportProcessorTests` covers what the job then does.

## What `FunctionTestFixture` gives you

It starts one `postgres:16` container, creates `cms_blazor_direct` + `cms_backoffice_direct` +
`cms_consumer_direct`, runs `Database.MigrateAsync()` on all three, and builds a `ServiceProvider`
from a bare `ServiceCollection` holding the registrations `BackOffice.WebApi`'s and
`PublicSite.WebApi`'s `Program.cs` make, **minus** controllers, Swagger, JWT, CORS, the web host
and Hangfire dispatch.

Resolvable out of the box:

| Service | Notes |
| --- | --- |
| `ICmsUnitOfWork<BackOfficeIdentityEntity>` / `<ConsumerIdentityEntity>` | `cms_blazor` repositories — `Page`, `File`, the 4 catalogue ones, `SupportCatalogueImport`, `Estimation`, `EstimationSupportItemPrice`, `EstimationExport` |
| `IBackOfficeUnitOfWork<BackOfficeIdentityEntity>` | `cms_backoffice` repositories (incl. `PartnerRepository`) |
| `IConsumerUnitOfWork<…>` | `cms_consumer` — `ConsumerRepository` |
| `IIdentityContext<BackOfficeIdentityEntity>` / `<ConsumerIdentityEntity>`, `UserManager<>`, `RoleManager<>` | both identity sides |
| `IFileStorageService` | `LocalFileSystemStorageService` rooted at a temp dir, deleted on dispose |
| `IHtmlToPdfRenderer` | real PuppeteerSharp renderer — see the Chromium caveat below |
| `IConsumerPasswordResetService` | the forgot-password flow, wired to the fake email sender |
| `SupportCatalogueImportProcessor`, `EstimationExportProcessor` | both job classes |
| `CmsDbContext`, `BackOfficeIdentityDbContext`, `ConsumerIdentityDbContext` | prefer a repository/UoW unless the test is specifically about `DbContext` behaviour |

Facts that will bite you:

- **`IHttpContextAccessor.HttpContext` is null throughout** — deliberately, because that is exactly
  the condition a real Hangfire job runs under. So there is **no current user**:
  `BaseUnitOfWork.SaveChangesAsync` leaves `CreatedBy`/`ModifiedBy` null via `TryGetCurrentUser()`.
  Don't assert on those fields, and don't test a path that calls `IIdentityContext<T>.CurrentUser`
  directly — **both** `BackOfficeIdentityContext` and `ConsumerIdentityContext` throw here, by
  design. This is the real constraint on what can be function-tested: `EstimationExportProcessor`
  works because it never reads `CurrentUser`, while most `Estimations` *handlers* do, and belong in
  an `e2e-endpoint-test` instead.
- **`IHtmlToPdfRenderer` is the real thing, not a fake.** With an empty `PuppeteerPdfOptions`,
  the first render downloads a bundled Chromium to the OS temp directory — slow on a cold machine,
  and it needs network access. Budget for it, or avoid triggering a real render.
- **The two fixtures use different databases** (`*_direct`) and share no data with `E2EFixture`.

### Test doubles for the two outbound integrations

A bare `ServiceCollection` has no web host, so there is no real SignalR `IHubContext`; and a test
must never send real email. The fixture registers a fake for each as a **singleton**, exposed
directly on the fixture:

| Property | Stands in for | Use it to assert |
| --- | --- | --- |
| `_fx.ExportNotifier` | `IEstimationExportNotifier` | `.LastFor(estimationId)` → who was notified and with what `Status`/`FileName` |
| `_fx.EmailSender` | `IEmailSender` | `.LastEmailTo(email)` → pull an OTP or reset link back out of the captured HTML body |

`FakeEmailSender` is what makes the OTP flows testable at all — `E2EFixture` cannot intercept
email, so its HTTP-level tests can only cover the rejection paths (wrong code, garbage token),
while the success path has to be a function test.

Both accumulate for the **whole run** across every test in the collection. Always look up by key
(`LastEmailTo(thatTest'sEmail)`, `LastFor(thatTest'sEstimationId)`) — never by index or count, or
you'll read a sibling test's notification.

The migrations that run include `SeedBackOfficeAdmin` and `SeedWebUiPartners` (Architecture.md
§4.1), so `cms_backoffice_direct` already contains the 5 role rows, the bootstrap admin, and the
two WebUI partner rows. Don't re-create those; don't assume `cms_backoffice` is empty.

## Workflow

### 1. Confirm the class is resolvable

Check the target's constructor dependencies against the table above. If it needs something the
fixture doesn't register (most likely: the class itself, or anything consumer-side), go to
"Extending the fixture" first — otherwise `GetRequiredService<T>()` throws at the first line of
your test with a DI error rather than anything informative.

### 2. Create/locate the test file

`tests/CmsBlazor.E2E.Tests/<Host>/FunctionTests/<ClassUnderTest>Tests.cs`, mirroring
`BackOffice/FunctionTests/SupportCatalogueImportProcessorTests.cs`:

```csharp
namespace CmsBlazor.E2E.Tests.BackOffice.FunctionTests;

// One or two lines: what this calls directly, and which test covers the HTTP path instead.
[Collection("FunctionTest")]
public sealed class MyProcessorTests
{
    private readonly FunctionTestFixture _fx;

    public MyProcessorTests(FunctionTestFixture fixture) => _fx = fixture;
}
```

`[Collection("FunctionTest")]` is load-bearing: it binds the fixture **and** keeps this test out of
the `"E2E"` collection, so it never queues behind the 3 API image builds.

### 3. Arrange through real services, not raw SQL

Unlike `e2e-endpoint-test` (which seeds via `tests/E2ESeedData/*.sql`), set up state here by
calling the same services the application uses — a repository `AddAsync` + `SaveChangesAsync`, or
`IFileStorageService.UploadAsync` for a blob. You already have a container and a DI graph; using
them keeps the arrange step honest about entity invariants instead of hand-writing an `INSERT`
that bypasses `BaseUnitOfWork`.

Put multi-step setup in a private helper returning the id you need, as
`CreatePendingImportAsync(fileName, contentType, bytes)` does.

Test asset files live under `tests/` and are found via **`_fx.RepoRoot`**:

```csharp
var bytes = await File.ReadAllBytesAsync(
    Path.Combine(_fx.RepoRoot, "tests", "NDIS-Support-Catalogue-2024-25-v1.2.xlsx"));
```

### 4. Use a fresh scope per phase — arrange, act, assert

This is the single most important pattern in this suite:

```csharp
var importId = await CreatePendingImportAsync(...);          // arrange (own scope, in the helper)

using (var scope = _fx.CreateScope())                        // act
{
    var processor = scope.ServiceProvider.GetRequiredService<SupportCatalogueImportProcessor>();
    await processor.ProcessAsync(importId);
}

using (var scope = _fx.CreateScope())                        // assert
{
    var unitOfWork = scope.ServiceProvider.GetRequiredService<ICmsUnitOfWork<BackOfficeIdentityEntity>>();
    var import = await unitOfWork.SupportCatalogueImportRepository.Query.SingleAsync(i => i.Id == importId);
    Assert.Equal(SupportCatalogueImportStatus.Completed, import.Status);
}
```

Each scope gets its own `DbContext` and its own change tracker. Asserting in the **act** scope can
read entities straight out of the tracker and pass on state that was never written — the exact
class of bug these tests exist to catch. A separate assert scope forces a real database read.
It also matches production: Hangfire's activator gives each job its own scope.

### 5. Assert on read-back state, not "it didn't throw"

Re-query and check what actually landed, especially across FK relationships:

```csharp
var item = await unitOfWork.SupportItemRepository.Query.SingleAsync(i => i.SupportItemNumber == number);
var group = await unitOfWork.RegistrationGroupRepository.Query.SingleAsync(g => g.Id == item.RegistrationGroupId);
Assert.Equal(groupNumber, group.RegistrationGroupNumber);
```

A row can save "successfully" with a silently-orphaned FK; only reading it back proves otherwise.
Where a job reports its own outcome, assert the full set (`Status`, `TotalRowCount`,
`SucceededRowCount`, `FailedRowCount`, `ErrorMessage`) — a partial-success bug shows up as a count
mismatch while `Status` still says `Completed`.

**Comment any non-obvious expected number with why it is what it is**, verified against the real
input rather than assumed. The existing suite asserts `TotalRowCount == 622` but
`SupportItemRepository.CountAsync() == 620`, with a comment explaining that two source cells have a
trailing space that trims into a collision with an existing item number — so the upsert correctly
lands on the same entity. Without that note the next reader "fixes" a passing test.

### 6. Keep tests isolated — the database is shared and never reset

Every test in the `"FunctionTest"` collection runs against **one** Postgres container for the whole
run, and nothing is rolled back between tests. Any test creating rows with a unique/natural key must
randomize it:

```csharp
var suffix = Guid.NewGuid().ToString("N")[..8];
var groupNumber = $"RG{suffix}";
var categoryNumber = Random.Shared.Next(80_000_000, 89_999_999);   // far from real catalogue numbers
```

Fixed literals collide with a sibling test, or with the ~600 rows the real-catalogue test imports —
and the failure surfaces as a confusing unique-constraint violation in whichever test happened to
run second. Pick a range real data can't reach, and assert with `SingleAsync(x => x.Key == yourKey)`
rather than a global `CountAsync()` unless the count is genuinely the subject.

### 7. Verify

```bash
dotnet build tests/CmsBlazor.E2E.Tests/CmsBlazor.E2E.Tests.csproj
dotnet format analyzers tests/CmsBlazor.E2E.Tests/CmsBlazor.E2E.Tests.csproj --diagnostics IDE0005 --verify-no-changes
dotnet test tests/CmsBlazor.E2E.Tests --filter "FullyQualifiedName~FunctionTests"
```

The `--filter` keeps the run to this collection: xUnit only instantiates a collection fixture when
one of its tests actually runs, so `E2EFixture` is never constructed and **no API image is built or
pulled**. Verified — the two existing function tests pass in ~2s from a clean Docker, leaving only
`postgres:16` and `testcontainers/ryuk` present. Drop the filter to run everything.

**A filtered function-test run leaves those two images behind**, unlike a full `dotnet test`.
Image cleanup lives in `E2EFixture.DisposeAsync` (`RemoveAllImagesAsync`); `FunctionTestFixture`
disposes its container but not the images. That's fine — they're the cheap ones, and the next run
reuses them — just don't read a non-empty `docker images` after a filtered run as a leak. Containers
*are* cleaned up either way.

## Extending the fixture

Add registrations to `FunctionTestFixture.InitializeAsync`'s `ServiceCollection`, next to the
existing ones:

- **A new job/handler class** — `services.AddScoped<MyProcessor>()`, mirroring how `Program.cs`
  registers it. Handlers resolved via `IMediator` in production usually still work better resolved
  directly here; the point is to call the class, not to re-test MediatR dispatch.
- **A new outbound integration** (another `CmsBlazor.Integration.*`) — follow the
  `FakeEmailSender`/`FakeEstimationExportNotifier` precedent: a fake in `Infrastructure/` recording
  calls in a `ConcurrentQueue`, registered as a singleton *and* as the interface
  (`AddSingleton<TFake>()` then `AddSingleton<IFace>(sp => sp.GetRequiredService<TFake>())`, so both
  resolve to one instance), exposed as a fixture property, with a `LastX(key)` lookup rather than
  index-based access. Never let a function test perform real outbound I/O.
- **A handler that reads `IIdentityContext<T>.CurrentUser`** — this needs a fake identity context,
  since the real one throws with no `HttpContext`. Weigh it against an `e2e-endpoint-test`, which
  gets a genuinely authenticated caller for free and is usually the cheaper answer for
  consumer-scoped handlers.
- **A new `ProjectReference`** — this fixture is the **only** sanctioned reason the E2E project
  references application code. Adding one for a function test is legitimate; adding one so an
  HTTP-level test can use an app type is not.

Keep the fixture's "same as `Program.cs`, minus the web host" character. If a test needs
controllers, auth, or Hangfire dispatch, it isn't a function test — write it against `E2EFixture`.

## Gotchas

- **Don't put a function test in `[Collection("E2E")]`.** It would build and start all three API
  images for a test that never makes an HTTP call, turning a seconds-long run into a minutes-long
  one.
- **The two fixtures use different databases** (`*_direct` vs. the E2E ones) and never share data.
  Nothing seeded in `tests/E2ESeedData/` is visible here — those scripts are read only by
  `E2EFixture.SeedDatabaseAsync`.
- **Don't assert on `CreatedBy`/`ModifiedBy`** — always null here (no `HttpContext`). `CreatedDate`/
  `ModifiedDate` *are* stamped and safe to assert on.
- **Hangfire job methods can't take a `CancellationToken`**, so `ProcessAsync(Guid id)` takes none.
  Don't add one to match the codebase's usual `async`/`CancellationToken` convention.
- **`fixture.CreateScope()` returns an `IServiceScope` you must dispose** — `using` it, and don't
  hold a resolved `DbContext`/UoW past the scope that produced it.
- If the class under test writes in batches, prefer an input that spans **more than one batch**
  (`SaveChangesBatchSize` is 50) when the batching itself is what you're testing — a 2-row input
  proves the natural-key upsert but never exercises a batch boundary.
