# CmsBlazor

A headless/stateless CMS on **.NET 10.0**, built around the NDIS Support Catalogue: three
independent Web APIs, two Blazor Server front-ends, and three isolated PostgreSQL databases.

## What's in here

| | Projects | Role |
| --- | --- | --- |
| **APIs** | `BackOffice.WebApi` · `PublicSite.WebApi` · `Identity.WebApi` | Editorial/admin CRUD · consumer content + catalogue + estimations · token issuance and password flows |
| **UIs** | `BackOffice.WebUI` · `PublicSite.WebUI` | Blazor Server front-ends. **Zero project references** — they consume the APIs over HTTP like any external client |
| **Back-end layers** | `Core` → `Database.*` → `Security`/`*.Security` → `DataExecutionQueries` → `BusinessCommands` | Strict one-way dependency flow; `Core` references nothing |
| **Integrations** | `Integration.HangFireProvider` · `PuppeteerPdf` · `SignalR` · `Smtp` | Leaf projects, one interface each, so business code never sees a vendor SDK |
| **Tests** | `E2E.Tests` · `BackOffice.WebUI.Tests` | Testcontainers-backed end-to-end + in-process function tests · bUnit component tests |

CQRS (MediatR) throughout, Repository + Unit of Work over an Execution Query abstraction,
soft-delete with audit/changed-tracking, per-domain JWTs, and a separate RS256
machine-to-machine partner auth layer.

## Quick start

```bash
docker compose up -d --build
```

Brings up Postgres, applies all migrations via a one-shot `migrate` job, then starts everything:

| | URL |
| --- | --- |
| BackOffice API (Swagger) | http://localhost:5290/swagger |
| PublicSite API (Swagger) | http://localhost:5291/swagger |
| Identity API (Swagger) | http://localhost:5292/swagger |
| BackOffice UI | http://localhost:5064 |
| PublicSite UI | http://localhost:5063 |
| Mailpit (dev inbox) | http://localhost:8025 — where password-reset OTPs and links land |
| Postgres | `localhost:5433` (not 5432 — avoids colliding with a local install) |

Migrations seed a bootstrap admin — **`admin@ndispricingtool.local` / `Admin@12345`** — plus the
partner rows both UIs need, so the BackOffice UI is usable immediately. PublicSite has
self-registration. Tear down with `docker compose down -v`.

## Build and test

```bash
dotnet build CmsBlazor.slnx                          # note: .slnx, not .sln
dotnet format analyzers --diagnostics IDE0005 --verify-no-changes

dotnet test tests/CmsBlazor.E2E.Tests                # needs Docker; fully self-contained
dotnet test tests/CmsBlazor.BackOffice.WebUI.Tests   # no Docker needed
```

`E2E.Tests` builds the API images if missing, starts its own throwaway Postgres + API containers,
migrates, seeds, runs, then removes everything it created — including the images. There is no CI
workflow; these run on demand.

## Documentation

- **[Architecture.md](Architecture.md)** — the full map: project graph, every layer, database
  design, token flows, testing, Docker, and a "known risks" register.
- **[.github/copilot-instructions.md](.github/copilot-instructions.md)** — coding rules, naming
  conventions, and don'ts. Read before writing code.
- **[CLAUDE.md](CLAUDE.md)** — the rule file: project architecture, what to do, and what not to
  do. Per-feature implementation details live in skills under
  [`.claude/skills/`](.claude/skills/) (indexed from CLAUDE.md).

## ⚠️ Before deploying anywhere real

This repo commits dev secrets by convention, and some are **not** placeholders: a live Azure
Storage account key, a real `PartnerJwt:PrivateKeyPepper`, working partner credentials for both
UIs, and the bootstrap admin password above. Rotate all of them and move them to a secrets
manager. See [Architecture.md §8](Architecture.md) for the full register with remediation steps.

## Deploying to Azure

[`azure-pipelines.yml`](azure-pipelines.yml) builds every image and pushes it to Azure Container
Registry (**Build**), then — on `main`, once approved — puts each project's image into **its own
existing Azure Container App** (**Deploy**). Each app keeps the settings, secrets, ingress and scale
configured on it in Azure; the deploy changes only its image.

| Image | Container App (pipeline variable) |
| --- | --- |
| `identity-api` | `identityApiContainerApp` |
| `backoffice-api` | `backOfficeApiContainerApp` |
| `publicsite-api` | `publicSiteApiContainerApp` |
| `backoffice-webui` | `backOfficeWebUiContainerApp` |
| `publicsite-webui` | `publicSiteWebUiContainerApp` |
| `migrate` | `migrationContainerAppJob` — a Container Apps **Job** |

Deploy runs [`pipelines/deploy-container-apps.sh`](pipelines/deploy-container-apps.sh) in three steps:
**check** (every app and the job exist in `containerAppsResourceGroup` and have a registry login for
the ACR — nothing changes if not) → **migrate** (the job onto this build's `migrate` image, run once,
waited on until it succeeds) → **apps** (each app onto its image, APIs before WebUIs, each waited on
until its new revision runs; a revision that fails to start fails the deploy while the previous one
keeps serving).

**One-time setup:**

1. **Names** — fill in `containerAppsResourceGroup` and the six names above in `azure-pipelines.yml`.
2. **Service connection** — an Azure Resource Manager connection named `cmsblazor-azure` (or change
   `azureServiceConnection`) whose principal has Contributor, or Container Apps Contributor, on that
   resource group.
3. **Registry login** — each app and the job need a registry entry for the ACR (managed identity
   with AcrPull, or admin credentials): `az containerapp registry set` / `az containerapp job registry set`.
4. **Migration job** — a manually-triggered Container Apps Job with `ConnectionStrings__PostgresConnection`,
   `ConnectionStrings__BackOfficeIdentityConnection` and `ConnectionStrings__ConsumerIdentityConnection`
   (as secrets).
5. **Environment** — `cmsblazor-production` under Pipelines › Environments, with an **Approvals**
   check: that is the gate before anything is deployed.

What each app needs configured on it (never in this repo — see the warning above):

- every app: `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (TLS ends at the Container Apps ingress), target port `8080`;
- `identity-api`: both identity connection strings, `Jwt__BackOffice__SecretKey`, `Jwt__PublicSite__SecretKey`,
  `PartnerJwt__PrivateKeyPepper`, `Smtp__*`, `PasswordReset__PublicSiteWebUiBaseUrl`;
- `backoffice-api`: all three connection strings, `Jwt__SecretKey`, `PartnerJwt__PrivateKeyPepper` (byte-identical
  to identity-api's), `FileStorage__*`, `Smtp__*`;
- `publicsite-api`: `PostgresConnection`, `ConsumerIdentityConnection`, `Jwt__SecretKey`, `FileStorage__*`, `Smtp__*`,
  `EstimationSharing__PublicSiteWebUiBaseUrl` — and 1 vCPU / 2 GiB for headless Chromium;
- the WebUIs: `CmsApi__IdentityBaseUrl`, `CmsApi__BackOfficeBaseUrl` / `CmsApi__PublicSiteBaseUrl`, and
  `Partner__PartnerId`, `Partner__PartnerSignature`, `Partner__PublicKeyPem` for their production partner rows.

Keep every app at **one replica**: the two APIs host Hangfire servers, and ASP.NET Data Protection keys
aren't shared between replicas yet (Identity's reset tokens, the WebUIs' sign-in cookies).
