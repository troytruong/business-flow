---
name: hangfire-background-jobs
description: Add or change a Hangfire background job, or the BackOffice HangFireJobs admin feature (overview, recurring jobs, trigger/remove/requeue/delete). Covers queue-per-host routing, job registration, enqueue-after-commit, and the no-HttpContext rule. Use when writing a new job, moving work to the background, or changing /api/hangfire/v1.
---

## Topology

- Job storage: Hangfire's own PostgreSQL tables in **`cms_blazor`** (`UsePostgreSqlStorage` on
  `PostgresConnection`); no EF migration for them.
- Two hosts run servers against that one storage, **split by named queue** — load-bearing:

| Host | Queues | Jobs |
| --- | --- | --- |
| `BackOffice.WebApi` | `"default"` (unconfigured `AddHangfireServer()`) | `NDISSupportCatalogueImportProcessor`; `CampaignProcessor` (recurring) |
| `PublicSite.WebApi` | `"estimation-export"`, `"estimation-invite"` | `EstimationExportProcessor`, `EstimationSharingInviteProcessor` |

  Without the split a server could dequeue a job whose dependencies its host never registered
  (e.g. `ICmsUnitOfWork<ConsumerIdentityEntity>` doesn't exist in BackOffice).

## Adding a job

1. Class under `BusinessCommands/<Surface>/<Feature>/BackgroundJobs/`, entry method like
   `public async Task ProcessAsync(Guid id)` — no `System.Threading.CancellationToken` parameter
   (Hangfire only supplies `IJobCancellationToken`).
2. Put **`[Queue("<queue>")]`** on it matching the host. A new PublicSite queue must also be added
   to that host's `options.Queues`. Without the attribute the job lands on `"default"` and
   BackOffice picks it up.
3. Register it in that host's `Program.cs`: `builder.Services.AddScoped<MyProcessor>();`
   (Hangfire doesn't discover job classes).
4. Enqueue with `IBackgroundJobClient.Enqueue<MyProcessor>(p => p.ProcessAsync(id))` **after**
   `ExecuteInTransactionAsync` returns — never inside the lambda (the job can race the commit).
5. The job has **no `HttpContext`**: don't call `IIdentityContext<T>.CurrentUser` from any code it
   reaches. `BaseUnitOfWork.SaveChangesAsync` already tolerates "no user" (audit `*By` stay null).
6. Load entities you'll read with `Include` (materialized, not projected). Chunk bulk writes to
   ~50 rows per transaction (reference: `NDISSupportCatalogueImportProcessor`).
7. Push progress to the UI through an integration interface (e.g. `IEstimationExportNotifier`) —
   `BusinessCommands` never references a WebApi host.
8. Test with a function test (`e2e-function-test` skill); fakes exist for the notifiers and
   `IEmailSender` in `tests/CmsBlazor.E2E.Tests/Infrastructure/`.

## Recurring jobs

`CampaignProcessor` is the first: registered after `app` is built, by
`app.UseCampaignProcessorSchedule()` (BackOffice `Extensions/HangFireExtensions.cs`) with
`IRecurringJobManager.AddOrUpdate<CampaignProcessor>("campaign-processor", p => p.ProcessAsync(), cron)`
from `Campaigns:ProcessorCron` (default every minute; `"never"` → `RemoveIfExists`, which the E2E
fixture sets so no scheduled run moves money mid-test). It carries `[DisableConcurrentExecution]` so
two scheduled runs never overlap. Keep the work itself idempotent (see the `campaigns` skill) — an
on-demand run can still happen beside a scheduled one.

## HangFireJobs admin — `BusinessCommands/BackOffice/HangFireJobs`, `HangFireController`

- Route `api/hangfire/v1`, `[CmsBackOfficeAuthorize(Admin)]`: `GET overview`, `GET recurring-jobs`,
  `POST recurring-jobs/{id}/trigger`, `DELETE recurring-jobs/{id}`, `GET jobs`,
  `POST jobs/{id}/requeue`, `DELETE jobs/{id}`. Ids are plain strings (not Guids).
- Backed by `Integration.HangFireProvider`'s `IHangFireService` (wraps `JobStorage.Current`,
  `IMonitoringApi`, `IBackgroundJobClient`, `IRecurringJobManager`); register with
  `AddHangFireProvider()` **after** `AddHangfire`/`AddHangfireServer`. The implementation class is
  `Services.HangFireService` — not `HangFireProvider`, which would collide with the project's root
  namespace.
- The first feature with **no entity/repository/unit of work**: handlers are plain
  `IRequestHandler<,>`, responses derive from `BaseApiResponse<TSelf>` (Hangfire data has no
  `Guid Id`). The id is the route's `[RequiredText]` (and the jobs list's `from`/`count` are `[Range]`
  annotations); `IHangFireService` returning `false` → `NotFound`, so there's no validation handler.
- The Hangfire dashboard (`app.UseHangfireDashboard()`, `/hangfire`) stays alongside for visual
  inspection.
- Tests: `tests/CmsBlazor.E2E.Tests/BackOffice/HangFireControllerTests.cs`.
