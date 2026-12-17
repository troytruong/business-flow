---
name: estimation-pdf-export
description: Work on the asynchronous estimation PDF export pipeline — export request (get-or-create), explicit regenerate, status polling, download, the EstimationExportProcessor Hangfire job, HTML templates rendered by headless Chromium (PuppeteerPdf), blob storage of the PDF, and the SignalR push to the consumer. Use when changing export endpoints, the PDF template/layout, the export job, or the real-time notification.
---

## Flow

1. `POST /api/estimation/v1/{id}/export` → `ExportEstimationCommandHandler` (owner **or** shared
   consumer): **get-or-create** an `EstimationExportEntity` (`Status = Pending`), backed by a unique
   index on `EstimationId`; an existing row is returned untouched whatever its status. Enqueue the
   job **after** the transaction commits.
2. `EstimationExportProcessor` (`BusinessCommands/PublicSite/Estimations/BackgroundJobs/`,
   `[Queue("estimation-export")]`, registered in PublicSite `Program.cs`): loads the estimation
   with `Include` (lines + category data), renders `Templates/EstimationExportTemplate.html` (+
   `…BudgetTypeSection`, `…CategorySection`, `…LineRow` partials, grouped by support budget type)
   via `IHtmlToPdfRenderer`, uploads the PDF with `IFileStorageService`, sets
   `Status`/`BlobName`/`SizeInBytes`/`CompletedAt` (or `Failed` + `ErrorMessage`), then pushes an
   `IEstimationExportNotifier` message.
3. `GET {id}/export` → status (`Pending`/`Processing`/`Completed`/`Failed`), owner or shared.
4. `GET {id}/export/download` → `GetEstimationExportDownloadQueryHandler` returns a plain
   stream result (no `BaseHandler`); 404 unless `Completed` with the blob present.
5. `POST {id}/export/regenerate` → `RegenerateEstimationExportCommandHandler`, **owner only**:
   resets the existing row to `Pending` and re-enqueues; the processor deletes the previous blob
   after uploading the new one. Regeneration only ever happens through this explicit action.

## Infrastructure

- **PDF rendering** — `Integration.PuppeteerPdf` (`IHtmlToPdfRenderer`, `PuppeteerHtmlToPdfRenderer`):
  a **singleton**, lazily launched headless Chromium reused across renders; registered with
  `AddPuppeteerPdfRendering` in PublicSite only.
  - `PuppeteerPdf:ExecutablePath` set (Docker images: system Chromium) → no download. Empty (local
    `dotnet run`, E2E function tests) → Chrome is downloaded to `PuppeteerPdf:DownloadPath`,
    defaulting to `<LocalApplicationData>/CmsBlazor/puppeteer-chromium`. **Never point it at the
    temp folder**: macOS's temp cleanup hollows the install out (`Info.plist`, code signatures…)
    and every Chrome launch then crashes (`EXC_BREAKPOINT` → "Session closed"/`TargetCrashed`).
    The renderer re-downloads a macOS install that has lost its `Info.plist`.
- **Real-time push** — `Integration.SignalR`: `EstimationExportHub` at `/hubs/estimation-export`,
  `AddEstimationExportRealtime()`. The hub is a **pure notification channel** (clients never invoke
  methods); each connection joins `consumer:{id}` using its **own authenticated** id, never a
  client-supplied one. Message payloads use plain strings (`Status` as string) so the integration
  project doesn't depend on `Database.Cms`. `EstimationSharingInviteNotifier` reuses this same hub.
- **Hub auth** — WebSocket handshakes can't send headers, so PublicSite `Program.cs`'s
  `OnMessageReceived` reads `access_token` from the query string **only** for paths starting with
  `/hubs/estimation-export`. Don't widen that condition.
- Storage provider rules: see `files-storage`.

## Front-end & tests

- `PublicSite.WebUI`: `Services/EstimationExportRealtimeClient.cs` wraps the `HubConnection`
  (supplies the consumer's JWT through `AccessTokenProvider`, which the SignalR client sends as
  the `access_token` query value); `EstimateDetail.razor`/`MyEstimates.razor`
  subscribe to it and keep a click-to-recheck fallback (a reconnecting circuit misses pushes).
- `tests/CmsBlazor.E2E.Tests/PublicSite/EstimationControllerTests.cs` (endpoints) and the function
  test `PublicSite/FunctionTests/EstimationExportProcessorTests.cs` (uses
  `FakeEstimationExportNotifier`).
