---
name: up-cmsblazor
description: Rebuild and (re)start CmsBlazor's Docker Compose dev stack in place with a single `docker compose up -d --build`, then clear Docker's local build-record history. Use when asked to rebuild/restart/refresh the dev stack, or to pick up recent source changes in the running containers -- not for a full build+migrate+smoke-test verification (see run-cmsblazor for that) or for running the E2E test suite (E2EFixture manages its own separate, throwaway containers).
---

Run `.claude/skills/up-cmsblazor/up.sh` — it runs these two commands, in order,
from the repo root:

```bash
docker compose up -d --build
docker buildx history rm --all
```

## What each one does

1. **`docker compose up -d --build`** — rebuilds every service's image from current
   source and (re)creates any container whose image or config changed, in the
   background. The one-shot `migrate` service runs automatically as part of this
   (it gates the other services' startup -- see `docker-compose.yml` and the
   `ef-migrations` skill), so there is no separate migration
   step to run by hand.
2. **`docker buildx history rm --all`** — clears BuildKit's local build-record
   history (`docker buildx history ls`/`rm`). This is housekeeping only: it does
   **not** touch image layer cache or the images `up --build` just produced, and
   has no effect on the running containers. Run it best-effort -- an older
   Docker/buildx without the `history` subcommand, or nothing to clear, is not a
   failure; don't let it block reporting the stack as up.

## Gotchas

- **This restarts every running container**, including any you already had open
  in a browser tab -- a live Blazor Server (WebUI) circuit in that tab dies with
  the container and needs a full page reload, not just a retry, to reconnect.
  Say so when you run this for the user, the same way you would for any other
  action that disrupts a shared, running environment.
- **The E2E suite shares this stack's image tags, but will not take the stack
  down.** `E2EFixture`'s teardown runs `docker rmi` on
  `stateless-cms-{backoffice,publicsite,identity}-api:latest` and `postgres:16` --
  the same tags Compose builds here. It uses a plain `rmi` (no `--force`) and only
  logs failures, so while these containers are *running* Docker refuses the
  removal (`conflict: ... must be forced`) and the stack keeps running untouched.
  Verified directly, not assumed. The real cost is deferred: once the stack is
  stopped, nothing holds those tags any more, so a later E2E run deletes them and
  the next `up --build` pays a full rebuild. Nothing is corrupted either way --
  don't avoid running the tests, just expect the rebuild.
- If `up --build` fails on a missing project reference during restore/publish
  inside a Dockerfile (`NETSDK1004`), that Dockerfile is missing a `COPY` line
  for a project added since it was last touched -- see `run-cmsblazor`'s SKILL.md
  Gotchas for the exact pattern.

## When to use this vs. `run-cmsblazor`

- **This skill**: you just changed code and want the dev stack running that
  change, fast, for manual/browser verification -- no scripted smoke test.
- **`run-cmsblazor`**: you want the full build + migrate + drive-with-curl
  verification that the stack actually works end to end (`smoke.sh up`), or you
  need the partner-credential generation / troubleshooting guidance that skill
  covers.
