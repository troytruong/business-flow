---
name: run-cmsblazor
description: Build, run, and drive CmsBlazor's Docker Compose stack — the three WebApi hosts (BackOffice, PublicSite, Identity), the two Blazor WebUI front-ends, Postgres, and the one-shot migration job. Use when asked to start CmsBlazor, run the APIs or UIs, build the containers, apply migrations, seed a partner, or smoke-test the running stack end to end. For running the test suites instead, see the Test section.
---

CmsBlazor is a headless CMS exposed through three independent ASP.NET Core WebApi
hosts (BackOffice, PublicSite, Identity), plus two Blazor Server front-ends
(BackOffice.WebUI, PublicSite.WebUI) and Postgres — all wired together via
`docker-compose.yml` at the repo root. Drive it via
`.claude/skills/run-cmsblazor/smoke.sh` — it builds the containers, applies
migrations, then actually exercises all three APIs including a full Partner
(machine-to-machine) auth round trip.

**`smoke.sh` covers the APIs only.** The two WebUI services are part of the
Compose stack (`docker compose up -d` starts them) but the smoke script doesn't
drive them — everything it does is HTTP against the APIs. To check a UI, open it
in a browser (ports below) or run the bUnit tests (see Test).

All paths below are relative to the repo root.

## Prerequisites

- Docker (Docker Desktop or equivalent) — already running.
- .NET 10 SDK on the host, plus the `dotnet-ef` tool (used to apply migrations
  from the host against the containerized Postgres, and to build the partner
  generator):

```bash
dotnet tool install --global dotnet-ef   # if not already installed
export PATH="$PATH:$HOME/.dotnet/tools"
```

No `apt-get`/OS packages needed — this is pure Docker + .NET, no GUI toolkit.

## Run (agent path)

```bash
export PATH="$PATH:$HOME/.dotnet/tools"
.claude/skills/run-cmsblazor/smoke.sh up
```

This one command: builds all three images, clears BuildKit's local build-record
history (`docker buildx history rm --all` -- housekeeping only, doesn't touch image
layer cache or the images just built; non-fatal if it fails), starts Postgres + the
three APIs via `docker compose up -d`, waits for Postgres to report healthy, applies
the three EF Core migrations (`Database.Cms`/`Database.BackOfficeIdentity`/`Database.ConsumerIdentity`)
against the containerized Postgres, then **drives** the running stack:

1. Hits `/swagger/v1/swagger.json` on all three APIs (proves each booted and can
   reach its database).
2. Does an anonymous `GET /api/pages/v1` against PublicSite (proves a real
   DB round-trip on the read path).
3. Generates a real Partner row — RSA-2048 keypair, `SecretHash`, encrypted
   private key, signature — via `.claude/skills/run-cmsblazor/partner-gen`
   (a tiny console tool that calls the app's own `PartnerTokenService`
   directly, so the crypto is guaranteed correct) and inserts it into the
   running Postgres.
4. Exchanges that partner's credentials for a real RS256 access token at
   `POST /api/partner/token`.
5. Uses that token to register, then log in, a PublicSite consumer through
   the partner-gated `/api/publicsite/auth/*` endpoints.
6. Uses the same token to hit the partner-gated `/api/backoffice/auth/login`
   (with deliberately wrong credentials, to prove the gate passes through to
   real domain logic rather than rejecting at the gate itself).
7. Deletes the test partner and test consumer it created.

If the stack is already up and migrated, skip straight to driving it again:

```bash
.claude/skills/run-cmsblazor/smoke.sh drive
```

Tear everything down (containers, network, **and the Postgres volume**):

```bash
.claude/skills/run-cmsblazor/smoke.sh down
```

### Ports

| Service | Port | Notes |
|---|---|---|
| `backoffice-api` | `5290` | editorial/admin API |
| `publicsite-api` | `5291` | `Pages` is anonymous; catalogue + `Estimation` need a consumer token |
| `identity-api` | `5292` | token issuance for all three auth systems (user + partner) |
| `publicsite-webui` | `5063` | Blazor Server consumer site |
| `backoffice-webui` | `5064` | Blazor Server admin console — **5064 in Compose**, but `5083` under `dotnet run` (its `launchSettings.json`) |
| `postgres` | `5433` (not 5432!) | see Gotchas — avoids colliding with a native local Postgres |

The WebUI containers reach the APIs by Compose **service name** over the internal
network (`http://identity-api:8080`), not via these host ports — see the
`CmsApi__*BaseUrl` overrides in `docker-compose.yml`.

Migrations are applied by a separate one-shot **`migrate`** service (`docker/migrate/`,
EF Core migration bundles) that all three APIs gate their startup on
(`depends_on: condition: service_completed_successfully`). No API container
migrates itself. `docker compose up -d` therefore migrates for you — the manual
`dotnet ef database update` steps below are only needed when running the APIs on
the host against the containerized Postgres.

### Generating a partner credential directly

To seed a partner outside the smoke script (e.g. for manual `curl` exploration):

```bash
dotnet run --project .claude/skills/run-cmsblazor/partner-gen -- my-partner-id > seed.sql 2>creds.env
docker cp seed.sql stateless-cms-postgres-1:/tmp/seed.sql
docker exec stateless-cms-postgres-1 psql -U postgres -d cms_backoffice -f /tmp/seed.sql
source creds.env   # PARTNER_ID, PARTNER_SIGNATURE, PUBLIC_KEY_ONELINE
```

Second arg overrides scopes, third overrides the pepper — see the tool's
`Console.Error.WriteLine("Usage: ...")` for the exact signature.

**The pepper default is a hand-maintained copy of config, and has drifted before.**
`partner-gen` wraps the generated private key with a passphrase derived from
`PartnerJwt:PrivateKeyPepper`; `identity-api` must derive the identical passphrase to
decrypt it at token-issuance time. The tool hardcodes its own default copy of that
value, so if `appsettings.json` is rotated and the tool isn't (this has already
happened once), every partner it generates inserts cleanly and then fails at
`POST /api/partner/token` — `smoke.sh` step 4 is where you'd see it, as a token
request that fails for no apparent reason. Confirm they agree before debugging
anything else:

```bash
grep -h PrivateKeyPepper src/CmsBlazor.Identity.WebApi/appsettings.json \
                         src/CmsBlazor.BackOffice.WebApi/appsettings.json
grep 'args.Length > 2' .claude/skills/run-cmsblazor/partner-gen/Program.cs
```

All three must print the same value (currently
`O6mqGS/+c4OxAdE7KyiK4FQ6cfvHgIUjeY5fyEHkdK8ap978LHp6BABY0woiXjOO`).

## Run (human path)

```bash
docker compose up -d --build
```

(The `up-cmsblazor` skill wraps this exact command plus a `docker buildx history
rm --all` housekeeping step afterward -- use it when you want that in one step.)

The `migrate` service applies all three databases' migrations before the APIs start,
so there is nothing to run by hand. (You only need `dotnet ef database update
--project src/CmsBlazor.Database.<X> --connection "Host=localhost;Port=5433;..."`
when running a host-side `dotnet run` against this containerized Postgres — see
`docker-compose.yml`'s comments for the exact three commands.)

Swagger UI is at `http://localhost:5290/swagger` (BackOffice — currently 500s, see
Gotchas), `http://localhost:5291/swagger` (PublicSite), `http://localhost:5292/swagger`
(Identity). The UIs are at `http://localhost:5064` (BackOffice) and
`http://localhost:5063` (PublicSite).

**Both UIs work out of the box — the `migrate` service seeds their prerequisites.**
Two `Database.BackOfficeIdentity` migrations run embedded SQL from
`src/CmsBlazor.Core/Sql/`:

- `SeedBackOfficeAdmin` — the 5 `BackOfficeRoles` rows plus a bootstrap admin,
  **`admin@ndispricingtool.local` / `Admin@12345`**. Use this to log into
  BackOffice.WebUI. (It's a committed dev credential; change it in any real
  environment — there's no forced-reset flow.)
- `SeedWebUiPartners` — the `backoffice-webui` and `public-site-webui` partner rows
  matching the `Partner:*` values already in each WebUI's `appsettings.json`, so
  their partner-gated login/register calls succeed with no manual partner seeding.

PublicSite.WebUI has self-registration, so create a consumer through its own
`/register` page.

Stop with `docker compose down` (add `-v` to also wipe the DB volume).

## Test

Build verification:

```bash
dotnet build CmsBlazor.slnx
dotnet format analyzers --diagnostics IDE0005 --verify-no-changes
```

Two test projects exist (there is still no CI workflow):

```bash
dotnet test tests/CmsBlazor.E2E.Tests               # needs Docker
dotnet test tests/CmsBlazor.BackOffice.WebUI.Tests  # bUnit, no Docker
```

**`CmsBlazor.E2E.Tests` does not use this skill's Compose stack, and must not be
run against it.** `E2EFixture` is self-contained: it builds the 3 API images via
`docker compose build` if missing, then starts its **own** throwaway Postgres +
API containers on a random host port and its own network, migrates, seeds
`tests/E2ESeedData/*.sql`, and removes every container, network and image it
touched on the way out. It shares only the *images* with the dev stack, never the
running containers or the database. So:

- Don't `smoke.sh up` first "so the tests have something to run against" — they
  don't need it, and the dev stack's data is invisible to them.
- Running both at once is safe for the *containers* (different host ports,
  different volumes; it just costs a duplicate Postgres) -- but the two **share
  image tags**. `E2EFixture`'s teardown `docker rmi`s
  `stateless-cms-{backoffice,publicsite,identity}-api:latest` and `postgres:16`,
  the same tags Compose uses. It's a plain `rmi` (no `--force`) and failures are
  only logged, so while the dev stack is running Docker refuses the removal and
  the stack survives; once the stack is stopped, the next E2E run deletes those
  tags and your following `docker compose up --build` rebuilds from scratch.
- `dotnet test` leaves a clean `docker images` behind. If you've just run it and
  then run `smoke.sh up`, expect a full image rebuild (fast, from layer cache).

Use `smoke.sh` when you want a **live stack to poke at**; use `dotnet test` when
you want a **verdict**.

## Gotchas

- **`docker-compose.yml` is dev-only.** Every image's Dockerfile defaults
  `ASPNETCORE_ENVIRONMENT=Production`; the compose file overrides it to
  `Development` (loading `appsettings.Development.json`). Production consumes the
  images `azure-pipelines.yml` pushes to Azure Container Registry, each deployed
  into its own existing Azure Container App (README "Deploying to Azure") —
  there is no prod compose file, and adding one would be unexercised
  scaffolding.
- **All outbound email lands in Mailpit** (`mailpit` service, SMTP `1025`, inbox
  **http://localhost:8025**) — forgot-password OTPs/links, registration OTPs,
  admin temporary passwords, estimation-sharing invites. Nothing is sent
  externally; each API's `Smtp__Host` is overridden to `mailpit`, with empty
  credentials and `EnableSsl` false.
- **Postgres is on host port 5433, not 5432.** A native/local Postgres install
  is common on dev machines and already owns 5432; the compose file maps to
  5433 to avoid the collision. `dotnet ef database update` therefore needs an
  explicit `--connection` override (baked into `smoke.sh`) — the design-time
  factories' hardcoded `localhost:5432` connection strings are for a *native*
  local Postgres, not this container.
- **`backoffice-api`'s `/swagger/v1/swagger.json` returns 500.** Pre-existing,
  unrelated to Docker: `FilesController.UploadFile` uses `[FromForm] IFormFile`
  in a way Swashbuckle can't generate a schema for, so Swagger *generation*
  throws for the whole document. Every actual endpoint on that API works fine;
  only the swagger.json/UI is affected. Happens identically with `dotnet run`
  locally, not just in a container.
- **Partner (M2M) token issuance/verification used to fail intermittently
  (~30-50% of calls) — fixed, but `smoke.sh` still retries defensively.**
  `PartnerTokenService.GenerateAccessToken`/`ValidateAccessTokenAsync`
  (`src/CmsBlazor.Security/Services/PartnerTokenService.cs`) each create a
  fresh `RSA.Create()` per call and `using`-dispose it at method exit, but
  `Microsoft.IdentityModel.Tokens`'s default `CryptoProviderFactory` caches
  signature providers keyed by key material — since every partner's decrypted
  key is bit-identical across calls, a later call could get a cache hit
  pointing at a since-disposed RSA object from an earlier call, throwing
  `ObjectDisposedException` (visible, on signing) or silently collapsing into
  `TokenValidationResult.IsValid = false` (invisible, on verification — the
  async validation API swallows the exception instead of throwing). Fixed by
  setting `CryptoProviderFactory.CacheSignatureProviders = false` on both
  dynamically-created `RsaSecurityKey` instances. Verified with 10 back-to-back
  token requests for the same partner (previously ~40-50% would fail; now 0)
  and 9 back-to-back gate calls (previously some would silently 401; now 0) —
  both stopped only by the unrelated rate limiter. `smoke.sh`'s retry helper
  (`curl_with_gate_retry`) is kept as cheap insurance against the rate limiter
  and any future regression, not because the bug is still expected.
- **`dotnet add reference` on this machine emits Windows-style backslash
  paths** (`..\..\..\src\...`) in generated `.csproj` files, which has
  previously caused a stray literal directory named `bin\Debug` to appear
  under a project folder (a real folder whose name contains a backslash
  character, not a nested `bin/Debug`). If you regenerate `partner-gen`'s
  `.csproj`, fix the `<ProjectReference>` path separators to forward slashes
  by hand afterward.
- **Migrations are already applied to a fresh volume are a no-op, not an
  error** — `dotnet ef database update` against an up-to-date database prints
  "Failed executing DbCommand ... FROM cms.\"__EFMigrationsHistory\"" as
  transient log noise before succeeding; that line alone does not mean it
  failed. Look for `Done.` after it.

## Troubleshooting

- **`docker compose up` fails to bind port 5433 (or 5290/5291/5292)**: something
  else on the host already owns it. Check with `lsof -nP -iTCP -sTCP:LISTEN
  | grep <port>`; either stop that process or edit the port mapping in
  `docker-compose.yml`.
- **`dotnet publish` inside the Docker build fails with `MSB3552: Resource
  file "**/*.resx" cannot be found`**: a stray non-standard build-artifact
  directory (see the `bin\Debug` gotcha above) got copied into the build
  context. `.dockerignore` excludes `**/bin*/`/`**/obj*/` (note the trailing
  `*`, not just `**/bin/`) specifically to catch this; if it recurs, find and
  delete the offending directory under `src/` and rebuild with
  `docker compose build --no-cache <service>`.
- **A partner-gated call gets `429 Too Many Requests`**: the `auth` rate
  limiter policy (`RateLimiting:Auth`, default 10 req/60s, bucketed per
  client IP for these anonymous-header-based calls) — expected if you're
  scripting more than ~10 partner-auth calls in a burst. Wait out the window
  or raise the limit in `appsettings.json` for local testing.
