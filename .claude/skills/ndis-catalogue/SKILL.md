---
name: ndis-catalogue
description: Work on the NDIS Support Catalogue — BackOffice CRUD for support categories, registration groups, support items and per-jurisdiction prices; the PublicSite browse endpoints; support budget types; and the bulk CSV/XLSX import (upload + Hangfire processor). Use when changing catalogue entities, catalogue endpoints/pages, or the import parser/upsert.
---

## Model (`Database.Cms`)

| Entity (table) | Key points |
| --- | --- |
| `NDISSupportCategoryEntity` (`NDISSupportCategories`) | natural key `SupportCategoryNumber`; `SupportBudgetCode` (`NDISSupportBudgetType`) |
| `NDISRegistrationGroupEntity` (`NDISRegistrationGroups`) | natural key `RegistrationGroupNumber` |
| `NDISSupportItemEntity` (`NDISSupportItems`) | unique `SupportItemNumber`; FKs to category + group (`Restrict`); `CatalogueStatus` (`Current`/`Legacy`); `Unit` (`NDISSupportUnit`, source codes E/H/D/WK/MON/YR) |
| `NDISSupportItemPriceEntity` (`NDISSupportItemPrices`) | FK to item (`Cascade`); unique `(NDISSupportItemId, Jurisdiction)`; `PriceLimit` null = quotable |
| `NDISSupportBudgetTypeEntity`, `NDISSupportBudgetTypeCategoryEntity` | master data (Core/CapacityBuilding/Capital/Recurring + category mapping), seeded once by `SeedNDISSupportBudgetTypes` — never changed by imports |
| `NDISSupportCatalogueImportEntity` (`NDISSupportCatalogueImports`) | import tracking: `FileName`, `ContentType`, `BlobName`, `Status`, `TotalRowCount`, `SucceededRowCount`, `FailedRowCount`, `ErrorMessage`, `StartedAt`, `CompletedAt` |

Full design: Architecture.md §3.2.1–3.2.2.

## BackOffice CRUD

`NDISSupportCategories`, `NDISRegistrationGroups`, `NDISSupportItems`, `NDISSupportItemPrices` —
each `api/<feature>/v1` with `GET`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}`, class-level
`[CmsBackOfficeAuthorize(Admin, Editor)]`, standard `Get*Query`/`Get*ByIdQuery`/`Create*`/`Update*`/`Delete*`
handlers; request annotations plus a `Validations/Commands/<Command>ValidationHandler` per write
(uniqueness, references, delete-while-referenced).
- Create/update check referenced rows exist first (clean `ValidationFailed`, not a
  `DbUpdateException` from the FK).
- Deletes are soft. Categories and registration groups **block** deletion (`DeletionFailed`) while
  any support item references them; item delete doesn't check prices (soft delete never cascades).

## PublicSite browse (`[CmsPublicSiteAuthorize]`, any consumer)

- `GET /api/ndissupportcategories/v1` — `GetNDISSupportCategoriesQuery`
- `GET /api/ndissupportitems/v1/category/{supportCategoryNumber:int}` — `GetNDISSupportItemsBySupportCategoryNumberQuery`
- `GET /api/ndissupportitemprices/v1/item/{supportItemNumber}` — `GetNDISSupportItemPricesBySupportItemNumberQuery`
- These are the reference for **projection without `Include`**: `ToItemResultQueryable()` projects
  `entity.Prices.Select(...)` straight into SQL.

## Bulk import — `BusinessCommands/BackOffice/NDISSupportCatalogueImports`

- `POST /api/ndissupportcatalogueimports/v1` (multipart) → `UploadNDISSupportCatalogueImportCommand`:
  validate (`.csv`/`.xlsx`, ≤ 25 MB), upload via `IFileStorageService`, insert the import row
  (`Pending`) in a transaction, and **only after it commits**
  `IBackgroundJobClient.Enqueue<NDISSupportCatalogueImportProcessor>(p => p.ProcessAsync(id))`.
  `GET` / `GET {id}` report status. No update/delete.
- `BackgroundJobs/NDISSupportCatalogueImportProcessor.cs` (queue `"default"`, BackOffice host,
  registered via `AddScoped` in `Program.cs`; `ProcessAsync(Guid)` takes no `CancellationToken`):
  - Parsing: `Parsing/SupportCatalogueFileReader` (hand-rolled RFC4180 CSV; XLSX via ClosedXML,
    "Current Support Items" sheet by name or first sheet) + `SupportCatalogueRowMapper` (exact
    header text, including source quirks). Only the "Current Support Items" layout is supported;
    wrong headers fail cleanly.
  - Upsert by natural key with existing rows **preloaded into dictionaries** — no per-row queries.
  - Category upsert sets `SupportBudgetCode` from `NDISSupportBudgetTypeCategoryEntity`, not the file.
  - **Batches of 50 (`SaveChangesBatchSize`), each in its own `ExecuteInTransactionAsync`**;
    `SucceededRowCount` updated inside each batch so `FailAsync` can report partial completion.
    This is the reference pattern for any bulk write.
  - Row-level parse errors are collected (`FailedRowCount`/`ErrorMessage`); only structural
    problems fail the whole import.
- Source workbook for testing: `tests/NDIS-Support-Catalogue-2024-25-v1.2.xlsx`. (Some comments
  cite an `…-ER-diagram.mmd` that isn't in the repo.)

## Front-ends & tests

- BackOffice: `SupportCatalogue.razor`, `CatalogueImports.razor` (bUnit: `tests/CmsBlazor.BackOffice.WebUI.Tests/SupportCatalogueTests.cs`).
  PublicSite: `EstimateTool.razor` browses the catalogue.
- E2E controller tests under `tests/CmsBlazor.E2E.Tests/{BackOffice,PublicSite}/NDIS*ControllerTests.cs`
  (seed data `tests/E2ESeedData/seed-e2e-support-category.sql`); processor function test
  `BackOffice/FunctionTests/NDISSupportCatalogueImportProcessorTests.cs`.
