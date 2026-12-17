---
name: estimations
description: Work on consumer estimations in PublicSite — the Estimation header/line-item aggregate with price snapshots, owner-scoped reads and writes (create — a purchase paid in credits, list own+shared, get, favourite, alias rename; there is no delete), and sharing with other consumers (assign, pending invites, invite/resend email job, anonymous decline). Use when changing EstimationController, estimation handlers, sharing/invite behaviour, or the estimate pages. PDF export has its own skill (estimation-pdf-export).
---

## Model (`Database.Cms`)

- `EstimationEntity` (`Estimations`, soft-deletable): `OwnerId`, `OwnerFullName`, `OwnerEmail`
  (copied from the current consumer — **not an FK**, the consumer lives in `cms_consumer`),
  `IsFavourite`, `AliasName`, `EstimationSupportItemPrices` (lines), `SharedConsumers`.
- `EstimationSupportItemPriceEntity` (lines): **snapshot** of `NDISSupportItemId`,
  `SupportItemNumber`, `Jurisdiction`, `PriceLimit`, `Quantity`, `Subtotal` taken at build time,
  plus the traceability FK `LiveNDISSupportItemPriceId` (FK only — never assign the navigation).
  A catalogue re-import must never change a saved estimation. `PriceLimit`/`Subtotal` nullable
  (quotable items).
- `EstimationSharedConsumerEntity` (`EstimationSharedConsumers`, **not** soft-deletable — hard
  deleted on unshare): `EstimationId`, `ConsumerId` (**null = pending invite**),
  `ConsumerFullName`, `ConsumerEmail`, `InviteToken`, `InvitedDate`.

## Endpoints — `PublicSite.WebApi/Controllers/EstimationController.cs`

Route `api/estimation/v1`, class-level `[CmsPublicSiteAuthorize]` (any consumer — **no role gating**
to own or share).

| Route | Handler | Access |
| --- | --- | --- |
| `GET` | `GetMyEstimationsQuery` (paginated) | owned **or** shared with caller (incl. pending rows matched by email) |
| `GET {id}` | `GetEstimationByIdQuery` | owner or shared |
| `POST` | `StoreEstimationCommand` | creates **and pays** (credits), caller becomes owner; no cap |
| `PUT {id}/favourite`, `PUT {id}/alias` | `UpdateEstimationFavourite`, `UpdateEstimationAliasName` | owner (blank alias → null) |
| `POST {id}/shared-consumers` | `ShareConsumerToEstimationCommand` | owner |
| `DELETE {id}/shared-consumers/{sharedConsumerId}` | `RemoveSharedConsumerFromEstimationCommand` | owner, hard delete |
| `POST {id}/shared-consumers/{sharedConsumerId}/invite` | `InviteSharedConsumerCommand` | owner, pending rows only, repeatable |
| `POST shared-consumers/decline?token=` | `DeclineEstimationSharingCommand` | **`[AllowAnonymous]`** (per action) — token is the only credential |
| `…/export*` | see `estimation-pdf-export` | |

## Rules

- **Owner scope first, NotFound not Forbidden.** Filter by `OwnerId == consumer.Id` (or the
  owner-or-shared predicate for reads) on the base queryable **before** criteria, sorting, paging
  and both count calls; a mismatch returns `NotFound` so existence never leaks.
- **No delete — deliberately.** A consumer may not delete their own estimate from the WebUI or the
  API (`DeleteEstimationCommandHandler` was removed with the purchase model). Don't add one back.
- **Create validation**: annotations — ≥1 line (`[NotEmptyList]` on the controller's body
  parameter), every `Quantity` a whole number in 1–99 and no negative price (on
  `StoreEstimationSupportItemPriceRequest`); then `StoreEstimationCommandValidationHandler` — every
  `LiveNDISSupportItemPriceId` resolves (`NotFound` listing unknown ids), a consumer-entered
  `PriceLimit` may only **lower** a line below the catalogue price (quotable items with no catalogue
  price accept any non-negative value), and estimations are on sale. Every other command has its
  own `Validations/Commands/<Command>ValidationHandler` for ownership/visibility (NotFound). Build lines in memory and
  `AddAsync(header)` **once** (EF cascades the lines). Handler is `BaseHandler`, not paginated.
- **Create is a purchase** (details in the `product-catalogue` skill): the price is one `EACH` of
  the `ESTIMATION` product's default variant at its **CREDIT** price, read via `FindSellableAsync`
  before the transaction (none → 400 "Estimations are not available right now."). Then in ONE
  `ICmsUnitOfWork` transaction: `TryDebitAsync` the owner's available credits **first** (too few →
  400, nothing written), insert the estimation, and a `Paid` transaction created `Completed` with
  no recipient, `ReferenceEntityType.Estimation`, its history row and the `Outgoing` credit ledger
  row. Being shared an estimation costs nothing.
- **List/get materialize, then map**: `Include` lines + shared consumers, `ToListAsync()`, then the
  in-memory `ToItemResult()` — don't turn it into an `IQueryable` projection. Reads backfill a
  pending row's `ConsumerId`/`ConsumerFullName` when the caller's email matches.
- **Sharing**: the target must be an existing, distinct **`NDISParticipant`**, or an unregistered
  email → a **pending** row with an `InviteToken` and **no email sent**.
- **Invite/resend**: `InviteSharedConsumerCommandHandler` sets `InvitedDate` and, after commit,
  enqueues `EstimationSharingInviteProcessor` (queue `"estimation-invite"`, PublicSite) which
  emails a register link (`/register?email=`) and a decline link (`EstimationSharing:*` options,
  `Templates/EmailContents/EstimationSharingInvite.html`) and pushes
  `IEstimationSharingInviteNotifier` over the export hub.
- **Decline** works whether the row is pending or resolved. `InviteToken` is never returned by
  any API, so this path is covered by a **function test**
  (`PublicSite/FunctionTests/DeclineEstimationSharingCommandHandlerTests.cs`), not HTTP.
- Tracked loads for mutations (`Include` only what you modify); `AsNoTracking()` elsewhere.

## Front-end & tests

- PublicSite pages: `EstimateTool.razor` (build), `MyEstimates.razor`, `EstimateDetail.razor`
  (sharing, export), `EstimateInviteDecline.razor`; client `Services/PublicSiteApiClient.cs`.
- `tests/CmsBlazor.E2E.Tests/PublicSite/EstimationControllerTests.cs` (include a second consumer
  for owner-scope negatives). **Every consumer that creates an estimation must be funded** —
  `E2EFixture.RegisterAndLoginConsumerAsync(credits)` / `FundConsumerAsync`; the fixture's own
  consumer starts with 10,000 credits, function tests `EstimationSharingInviteProcessorTests`,
  `DeclineEstimationSharingCommandHandlerTests`.
