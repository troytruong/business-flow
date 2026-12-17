---
name: add-cqrs-feature
description: Add a new CQRS feature (entity, repository chain, MediatR commands/queries, controller, WebUI client, E2E test) to CmsBlazor by mirroring the reference `Pages` feature. Use when asked to add a new feature, entity, endpoint set, or admin/consumer resource to BackOffice.WebApi or PublicSite.WebApi.
---

The reference feature is **`Pages`** (`BusinessCommands/BackOffice/Pages` + read-only
`BusinessCommands/PublicSite/Pages`). Copy its shape exactly; deviate only where a sibling feature
already established the deviation (listed at the end).

## 1. Entity (`src/CmsBlazor.Database.<Db>/Entities/`)

- `FooEntity : BaseEntity` (gives `Id`, `CreatedDate/By`, `ModifiedDate/By`). Add `ISoftDeletable`
  for soft delete, `IChangedTrackable` if you need audit snapshots.
- Never set `Id` in the constructor — `BaseDataExecution.AddAsync` assigns it.
- Enum properties: define the enum under `Enums/` with
  `[JsonConverter(typeof(JsonStringEnumConverter))]`. The DB string conversion is automatic.
- Configure in the owning `DbContext.OnModelCreating`, **starting with**
  `entity.ToTable("Foos")` (entity name minus `Entity`, properly pluralised). Unique indexes,
  lengths, precision (`HasPrecision(18, 2)` for money-like decimals), relationships go here.
- No `DbSet<Foo>` property is needed — repositories use `Set<TEntity>()`. Add one only if a caller
  below `DataExecutionQueries` (e.g. `Identity.WebApi`, a `*.Security` service) must reach it.
- Add a migration → see the `ef-migrations` skill.

## 2. Data access chain (`src/CmsBlazor.DataExecutionQueries/`)

| File | Shape |
| --- | --- |
| `ExecutionQueries/DataExecutions/Foo/IFooExecution.cs` | `public interface IFooExecution : IDataExecutable<FooEntity> { }` (namespace `...ExecutionQueries.Foo` — no `DataExecutions` segment) |
| `ExecutionQueries/DataExecutions/Foo/FooExecution.cs` | `BaseDataExecution<TDbContext, FooEntity>, IFooExecution`, ctor `(IBaseIdentityContext, TDbContext)` |
| `Repositories/Interfaces/IFooRepository.cs` | `IFooRepository<TUserIdentity> : IBaseRepository<FooEntity, IFooExecution, TUserIdentity>` — extra members only for Foo's **detail logic** (writes, conditional updates, multi-step reads); never a pure query shape, never an `*ItemResult`, never a save |
| `Repositories/BackOffices/FooRepository.cs` | `sealed`, `BaseRepository<FooEntity, FooExecution, BackOfficeIdentityEntity>` (**concrete** execution here); implements Foo's detail logic itself, on `_dataExecution`'s common operations (`AddRelatedAsync`, `ExecuteUpdateAsync`) and `Query` — `FooExecution` stays empty |
| `Repositories/PublicSites/FooRepository.cs` | same with `ConsumerIdentityEntity`, including Foo's detail logic — only if PublicSite reads it |
| `UnitOfWorks/Interfaces/I*UnitOfWork.cs` + both implementations | add the repository property; resolve it in each ctor |
| `Extensions/ServiceCollectionExtension.cs` | register in **both** branches of `AddPostgresDataExecutionQueries<T>` |

Admin-only identity data (`BackOfficeIdentityEntity`, `BackOfficeRoleEntity`, `PartnerEntity`) gets a
`BackOffices/` repository only.

## 3. CQRS (`src/CmsBlazor.BusinessCommands/<BackOffice|PublicSite>/Foos/`)

```
CommandHandlers/  CreateFooCommandHandler.cs …
QueryHandlers/    GetFoosQueryHandler.cs, GetFooByIdQueryHandler.cs
Interfaces/Commands/FooCommands.cs   public record CreateFooCommand(CreateFooRequest Request) : IRequest<FooResponse>;
Interfaces/Queries/FooQueries.cs
Models/Requests/  CreateFooRequest.cs, SearchCriteriaFooRequest.cs
Models/Responses/ FooResponse.cs (sealed, BaseResponse<FooItemResult, FooResponse>), FooPaginatedResponse.cs
Models/Responses/DTOs/FooItemResult.cs (sealed, BaseItemResult<FooItemResult>)
Models/Enums/     FooCommandHandlerErrorCodes.cs, FooQueryHandlerErrorCodes.cs, FooSortByField.cs
Validations/Commands/  CreateFooCommandValidationHandler.cs … — data checks per command
Validations/Queries/   GetFooByIdQueryValidationHandler.cs … — data checks per query
QueryExtensions/  FooQueryHandlerExtensions.cs — Foo's own IQueryable → IQueryable ONLY
                  (BuildQueryWithSearchCriteria, OwnedBy, ToItemResultQueryable); the handler executes.
                  Generic ones (QueryById, ApplyOrderBy…) are DataExecutionQueries' QueryExtensions
Models/Responses/DTOs/Transformations/  FooTransformationExtensions.cs (ToEntity, ToItemResult — in memory)
Templates/        renderers + their embedded .html (only if the feature renders mail/HTML)
```

Validation runs before the handler, in two layers — **a handler holds none**:
1. **Request shape** — annotations on `CreateFooRequest` (or on the action parameter for a route or
   query value): `[RequiredText(256)]`, `[Code(64)]` (the label defaults to the field's name —
   pass one only when it should read differently), `[RequiredId(...)]`,
   `[PositiveWholeNumber(...)]`, `[NotEmptyList(...)]`, `[Range]`, `[AllowedValues]`… from
   DataAnnotations and `CmsBlazor.Core.Attributes.Validations`; `IValidatableObject` for cross-field
   rules. `[ApiController]` answers a 400 ValidationProblemDetails, `errors` keyed by field.
2. **Data** — `Validations/Commands/CreateFooCommandValidationHandler.cs`, a
   `BaseCommandHandlerDataValidation<CreateFooCommand, FooResponse>` whose constructor takes its
   services plus the command, with private `[CommandDataValidationMethod(order, nameof(M))]`
   methods returning `Response.Ok()` / `Response.Fail(msg, FooCommandHandlerErrorCodes.X)` — run in
   order, first failure wins (see `Pages/Validations/Commands/CreatePageCommandValidationHandler.cs`,
   and `Pages/Validations/Queries/GetPageByIdQueryValidationHandler.cs` for a query). Nothing to
   register: `CommandDataValidationBehavior` finds it by request type.

Handler flow (see `CreatePageCommandHandler`):
1. load anything a validator checked with `FirstAsync` (comment which validator); build the entity
   with `ToEntity()`;
2. mutate inside `_unitOfWork.ExecuteInTransactionAsync(async (uow, ct) => { …; await uow.SaveChangesAsync(ct); … })`
   — a concurrency guard (conditional update, unique-index catch) stays here;
3. `return await ToResponseAsync(itemResult)`.

- Reads: `AsNoTracking()` + `ToItemResultQueryable()` projection. **Every list is paginated** —
  `SearchCriteriaFooRequest : BasePaginatedSearchCriteria<FooSortByField>` (`[FromQuery]`; its
  constructor sets the default order), `BasePaginatedHandler<,>` (see `GetPagesQueryHandler`:
  count → `BuildQueryWithSearchCriteria` → count → `ApplyOrderBy` → `QueryByPaging` → project) and a
  `FooPaginatedResponse : BasePaginatedResponse<FooItemResult, …>`; never a bare `List<T>`.
- Map error codes to HTTP in the sealed response's `ToActionResult()`
  (`ValidationFailed`→400, `NotFound`→404, default→520). The client never sees the envelope of a
  failure: `ValidationProblemResultFilter` answers it as a ValidationProblemDetails —
  `errors: { "NotFound": ["Foo not found."] }`, the message as `title`, at that status.
- Updates: load **tracked**, mutate, save. Deletes: `RemoveAsync` (soft) unless the row is a pure
  link row.

## 4. Controller (`src/CmsBlazor.<BackOffice|PublicSite>.WebApi/Controllers/FoosController.cs`)

```csharp
[ApiController]
[Route("api/[controller]/v1")]
[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]   // or [CmsPublicSiteAuthorize]
public class FoosController : ControllerBase
{
    private readonly IMediator _mediator;

    public FoosController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetFooById(Guid id)
        => (await _mediator.Send(new GetFooByIdQuery(id))).ToActionResult();
}
```
Inject only `IMediator`. Prefer namespace `CmsBlazor.{Domain}.WebApi.Controllers` for new files.

## 5. Front-end, tests, docs

- WebUI: add DTOs in `Models/` and methods in `Services/*ApiClient.cs` — see `blazor-webui`.
- E2E: add/extend `tests/CmsBlazor.E2E.Tests/<Surface>/FoosControllerTests.cs` — see
  `e2e-endpoint-test` (seeded reads) or a round-trip fact like `PartnersControllerTests`.
- Add a skill for the feature if it has non-obvious rules, and a row in CLAUDE.md's
  feature → skill index.
- Verify: `dotnet build CmsBlazor.slnx`, `dotnet format analyzers --diagnostics IDE0005 --verify-no-changes`, `dotnet test`.

## Established deviations (copy them only for the same reason)

| Deviation | Where | Why |
| --- | --- | --- |
| Handler not on `BaseHandler`, response on `BaseApiResponse<TSelf>` | `HangFireJobs`, consent/credit history responses | data isn't a single `Guid`-Id item |
| Handler returns a plain class, not a response envelope | `GetFileDownloadQueryHandler` | streams a file |
| Repositories injected directly, not via the unit of work | consent history reads | read-only, BackOffice-only |
| Keyed by a string, not `{id:guid}` | `Partners` (`{partnerId}`), `HangFire` (`{id}`) | external identifiers |
| Materialize then map in memory (`Include` + `ToListAsync`) | `GetMyEstimationsQueryHandler` | mapper reads loaded collections |
| Shared functions in `BusinessCommands/Extensions/` (outside every feature) — anything a second feature needs moves there | `StringExtensions` (text rules), `ExceptionExtensions`, `DateTimeExtensions` |
| Shared functions that work through repositories in `DataExecutionQueries/Repositories/Extensions/` — `this I*Repository<TUserIdentity>`, other repositories as arguments, never the unit of work, never a save | `PartyLedgerExtensions`, `CatalogueExtensions`, `CreditSaleExtensions` | one rule shared by BackOffice and PublicSite handlers (e.g. "on sale", credit sale, ledger moves) |
| Conditional `ExecuteUpdate` instead of a tracked save | balance columns, transaction status | concurrency gate — see `transactions-payment-methods` |
| Class-level `[CmsBackOfficeAuthorize]` with no roles + action-level Admin | `BudgetsController` | `mine` actions open to every account |

Note: `Pages/BackgroundJobs/PageBackgroundJobs.ScheduledPublishAsync` is an unimplemented stub
(TODO), not a pattern to copy.
