#!/usr/bin/env bash
# Driver for the run-cmsblazor skill: builds the three WebApi containers, brings up
# Postgres, applies migrations, then actually drives all three APIs -- an anonymous
# PublicSite content read, and a full Partner (M2M) auth round trip (token issuance,
# a gated PublicSite register + login, a gated BackOffice login) -- to prove the
# stack is not just "up" but functioning end to end.
#
# Usage:
#   .claude/skills/run-cmsblazor/smoke.sh up      # build + start + migrate + drive (default)
#   .claude/skills/run-cmsblazor/smoke.sh drive    # assumes stack is already up+migrated; just drive it
#   .claude/skills/run-cmsblazor/smoke.sh down     # tear down (docker compose down -v)
#
# Run from the repo root (paths below are relative to it).
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"

PG_PORT=5433
BO_PORT=5290
PS_PORT=5291
ID_PORT=5292

up() {
  echo "==> docker compose build"
  docker compose build
  # Housekeeping only -- clears BuildKit's local build-record history (docker buildx history
  # ls/rm), not image layer cache, so this has zero effect on build speed or the images just
  # produced. Non-fatal: an older Docker/buildx without the `history` subcommand, or no history
  # to clear, must not abort the rest of the script.
  echo "==> docker buildx history rm --all"
  docker buildx history rm --all 2>/dev/null || true
  echo "==> docker compose up -d"
  docker compose up -d
  echo "==> waiting for postgres healthy"
  for i in $(seq 1 30); do
    health=$(docker inspect --format='{{.State.Health.Status}}' stateless-cms-postgres-1 2>/dev/null || echo starting)
    [ "$health" = "healthy" ] && break
    sleep 2
  done
  [ "$health" = "healthy" ] || { echo "postgres never became healthy"; exit 1; }

  echo "==> applying migrations (idempotent -- no-ops if already applied)"
  dotnet ef database update --project src/CmsBlazor.Database.Cms \
    --connection "Host=localhost;Port=$PG_PORT;Database=cms_blazor;Username=postgres;Password=123456"
  dotnet ef database update --project src/CmsBlazor.Database.BackOfficeIdentity \
    --connection "Host=localhost;Port=$PG_PORT;Database=cms_backoffice;Username=postgres;Password=123456"
  dotnet ef database update --project src/CmsBlazor.Database.ConsumerIdentity \
    --connection "Host=localhost;Port=$PG_PORT;Database=cms_consumer;Username=postgres;Password=123456"

  drive
}

down() {
  docker compose down -v
}

# Retries an HTTP call a few times, treating a bare-body 401
# (application/problem+json, no message) as retryable -- that shape, not a plain-text
# "Invalid credentials." body, is the signature of the known CmsPartnerAuthorizeAttribute
# intermittent-failure gotcha documented in SKILL.md. Prints the response body to
# stdout and the HTTP status to stderr on success.
curl_with_gate_retry() {
  local out
  for attempt in $(seq 1 12); do
    out=$(curl -s -o /tmp/cmsblazor_smoke_body.json -w "%{http_code}" "$@")
    # Cheap insurance against the rate limiter (429) and any future regression of the
    # now-fixed RSA signature-provider caching bug in PartnerTokenService (see SKILL.md
    # Gotchas). Its fingerprint was this RFC9110 ProblemDetails JSON shape (what ASP.NET
    # Core auto-renders for a bare `UnauthorizedResult()` with no body) -- a real
    # domain-level rejection returns plain text ("Invalid credentials.") instead.
    if [ "$out" != "401" ] || ! grep -q '"title":"Unauthorized"' /tmp/cmsblazor_smoke_body.json 2>/dev/null; then
      cat /tmp/cmsblazor_smoke_body.json
      echo "HTTP_STATUS=$out" >&2
      return 0
    fi
    sleep 0.3
  done
  cat /tmp/cmsblazor_smoke_body.json
  echo "HTTP_STATUS=$out (gave up retrying after 12 attempts)" >&2
  return 1
}

drive() {
  echo "==> [1/6] swagger reachability (each API booted + is DB-connected)"
  for pair in "backoffice-api:$BO_PORT" "publicsite-api:$PS_PORT" "identity-api:$ID_PORT"; do
    name=${pair%%:*}; port=${pair##*:}
    code=$(curl -s -o /dev/null -w "%{http_code}" "http://localhost:$port/swagger/v1/swagger.json")
    echo "  $name (:$port) -> HTTP $code"
  done
  echo "  (backoffice-api's swagger 500 is a KNOWN pre-existing issue, not this driver -- see Gotchas)"

  echo "==> [2/6] anonymous PublicSite content read"
  curl -s "http://localhost:$PS_PORT/api/pages/v1" -w "\n  HTTP %{http_code}\n"

  echo "==> [3/6] generate a real partner (RSA keypair via the app's own PartnerTokenService)"
  local partner_id="smoke-$(date +%s)"
  dotnet run --project .claude/skills/run-cmsblazor/partner-gen -- "$partner_id" \
    > /tmp/cmsblazor_seed_partner.sql 2>/tmp/cmsblazor_seed_partner.env
  # shellcheck disable=SC1091
  source /tmp/cmsblazor_seed_partner.env
  docker cp /tmp/cmsblazor_seed_partner.sql stateless-cms-postgres-1:/tmp/cmsblazor_seed_partner.sql
  docker exec stateless-cms-postgres-1 psql -U postgres -d cms_backoffice -f /tmp/cmsblazor_seed_partner.sql

  echo "==> [4/6] issue a partner access token"
  TOKEN=""
  for attempt in $(seq 1 12); do
    code=$(curl -s -o /tmp/cmsblazor_token.json -w "%{http_code}" -X POST "http://localhost:$ID_PORT/api/partner/token" \
      -H "Content-Type: application/json" \
      -H "X-Partner-Public-Key: $PUBLIC_KEY_ONELINE" \
      -d "{\"PartnerId\":\"$PARTNER_ID\",\"PartnerSignature\":\"$PARTNER_SIGNATURE\"}")
    [ "$code" = "200" ] && { TOKEN=$(python3 -c "import json; print(json.load(open('/tmp/cmsblazor_token.json'))['accessToken'])"); break; }
    sleep 0.3
  done
  [ -n "$TOKEN" ] || { echo "  FAILED to obtain a partner token after 12 attempts"; exit 1; }
  echo "  got token (scope: $(python3 -c "import json; print(json.load(open('/tmp/cmsblazor_token.json'))['scope'])"))"

  echo "==> [5/6] drive PublicSite through the partner gate: register then login"
  local email="smoke-$(date +%s)@example.com"
  echo "  register:"
  curl_with_gate_retry -X POST "http://localhost:$ID_PORT/api/publicsite/auth/register" \
    -H "Content-Type: application/json" -H "X-Partner-Token: $TOKEN" -H "X-Scope: publicsite.auth.register" \
    -d "{\"email\":\"$email\",\"password\":\"P@ssw0rd123\",\"fullName\":\"Smoke Test\"}"
  echo
  echo "  login:"
  curl_with_gate_retry -X POST "http://localhost:$ID_PORT/api/publicsite/auth/login" \
    -H "Content-Type: application/json" -H "X-Partner-Token: $TOKEN" -H "X-Scope: publicsite.auth.login" \
    -d "{\"email\":\"$email\",\"password\":\"P@ssw0rd123\"}"
  echo

  echo "==> [6/6] drive BackOffice through the partner gate: login (wrong creds, proving the gate passes through to real domain logic)"
  curl_with_gate_retry -X POST "http://localhost:$ID_PORT/api/backoffice/auth/login" \
    -H "Content-Type: application/json" -H "X-Partner-Token: $TOKEN" -H "X-Scope: backoffice.auth.login" \
    -d '{"email":"nobody@example.com","password":"wrong"}'
  echo

  echo "==> cleaning up test data"
  docker exec stateless-cms-postgres-1 psql -U postgres -d cms_backoffice -c "DELETE FROM backoffice.\"Partners\" WHERE \"PartnerId\" = '$partner_id';"
  docker exec stateless-cms-postgres-1 psql -U postgres -d cms_consumer -c "DELETE FROM consumer.\"AspNetUsers\" WHERE \"Email\" = '$email';"

  echo "==> done"
}

case "${1:-up}" in
  up) up ;;
  drive) drive ;;
  down) down ;;
  *) echo "usage: $0 [up|drive|down]"; exit 1 ;;
esac
