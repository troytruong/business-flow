---
name: generate-partner-sql
description: Generate a SQL script that creates a real, working CmsBlazor Partner (machine-to-machine auth) row — genuine RSA-2048 keypair, correctly-encrypted private key, real signature. Use when asked to create a partner, seed a partner, generate a partner SQL script, or provision machine-to-machine API access.
---

Generates a SQL `INSERT` for CmsBlazor's `backoffice."Partners"` table using
real cryptographic material, not placeholder values — a Partner row gates
`POST /api/partner/token` (machine-to-machine access to the BackOffice and
PublicSite auth endpoints), and its `SecretHash`/`EncryptedPrivateKeyPem`/
`PartnerSignature` columns can't be hand-written correctly: they require a
genuine RSA-2048 keypair, a SHA-256 hash, a PBES2-encrypted PKCS#8 private key,
and an RSA-SHA256 signature, all derived from each other in a specific way
(see `Architecture.md` §5 "Partner (machine-to-machine) auth"). This skill
runs `.claude/skills/run-cmsblazor/partner-gen`, a small console tool that
calls the app's own `CmsBlazor.Security.Services.PartnerTokenService`
directly — the same code `CreatePartnerCommandHandler` uses via the real
`POST /api/partners/v1` API — so the result is guaranteed correct.

All paths below are relative to the repo root.

## Generate

```bash
dotnet run --project .claude/skills/run-cmsblazor/partner-gen -- <partner-id> [scopes] [pepper] > partner.sql
```

- **`<partner-id>`** (required) — the external `PartnerId` string, must be
  unique in the `Partners` table.
- **`[scopes]`** (optional) — space-delimited list of actions this partner
  may request. Defaults to all **seven** that currently exist:

  | Scope | Gates |
  |---|---|
  | `backoffice.auth.login` | BackOffice login |
  | `publicsite.auth.register` | Consumer self-registration |
  | `publicsite.auth.login` | Consumer login |
  | `publicsite.auth.forgotpassword` | Step 1 — request OTP by email |
  | `publicsite.auth.forgotpassword.verify` | Step 2 — verify OTP, email reset link |
  | `publicsite.auth.resetpassword.otp` | Step 3 — second OTP at the reset page |
  | `publicsite.auth.resetpassword` | Step 4 — commit the new password |

  There is no `backoffice.auth.register` (BackOffice has no self-registration),
  and no scope for `change-password` — that one is `[CmsPublicSiteAuthorize]`,
  gated by the consumer's own token rather than a partner.

  Pass a narrower value in quotes to restrict a partner, e.g.
  `"publicsite.auth.login"`. **The four password-reset scopes are easy to forget**
  — a partner without them logs in fine and then 403s the moment a consumer uses
  forgot-password. Re-derive the current full list rather than trusting this table:

  ```bash
  grep -rho 'CmsPartnerAuthorize("[^"]*"' src | sed 's/.*("//;s/"//' | sort -u
  ```
- **`[pepper]`** (optional) — must equal the *target* environment's
  `PartnerJwt:PrivateKeyPepper` config value (in both `BackOffice.WebApi`'s
  and `Identity.WebApi`'s `appsettings.json`, or their env-var overrides).
  Defaults to the committed dev value,
  `O6mqGS/+c4OxAdE7KyiK4FQ6cfvHgIUjeY5fyEHkdK8ap978LHp6BABY0woiXjOO`.
  **If you're generating this for anything other than local dev with the
  default config, pass the real pepper explicitly** — otherwise
  `EncryptedPrivateKeyPem` will be wrapped with the wrong passphrase and
  Identity.WebApi won't be able to decrypt it to sign that partner's tokens
  (`GenerateAccessToken` throws at token-issuance time, **not** at insert
  time — the row looks perfectly fine and only fails later).

  > **Check this before relying on the default.** The generator's default is a
  > hand-maintained copy of the config value, and the two have already drifted
  > once (the config was rotated off `dev-pepper-CHANGE-ME-in-production` while
  > the tool still defaulted to it, silently producing unusable partners). Verify
  > they still agree:
  >
  > ```bash
  > grep -h PrivateKeyPepper src/CmsBlazor.Identity.WebApi/appsettings.json \
  >                          src/CmsBlazor.BackOffice.WebApi/appsettings.json
  > grep 'args.Length > 2' .claude/skills/run-cmsblazor/partner-gen/Program.cs
  > ```
  >
  > All three must show the same value. If they don't, pass the config value
  > explicitly as `[pepper]` and fix the tool's default in the same change.

The SQL goes to **stdout**; the credential the partner needs to actually call
`POST /api/partner/token` goes to **stderr**, shell-sourceable:

```bash
dotnet run --project .claude/skills/run-cmsblazor/partner-gen -- acme-corp > acme-corp.sql 2> acme-corp.env
cat acme-corp.env
#   PARTNER_ID='acme-corp'
#   PARTNER_SIGNATURE='<base64 RSA signature>'
#   PUBLIC_KEY_ONELINE='<PEM, newlines collapsed to spaces>'
```

Hand `PARTNER_ID` + `PARTNER_SIGNATURE` + the public key to the partner —
that's the one-time credential reveal (mirrors what the real
`POST /api/partners/v1` create endpoint returns). The randomly-generated
`PartnerSecret` used internally to derive those values is intentionally
**not** printed — like the real API, it's only needed at creation time and
is never required again.

## Apply the generated SQL

Against the local Docker Postgres (see the `run-cmsblazor` skill):

```bash
docker cp acme-corp.sql stateless-cms-postgres-1:/tmp/acme-corp.sql
docker exec stateless-cms-postgres-1 psql -U postgres -d cms_backoffice -f /tmp/acme-corp.sql
```

Against any other Postgres, just point `psql`/your migration tool at it —
the script is a single idempotent `INSERT ... ON CONFLICT ("PartnerId") DO
NOTHING;` with no other dependencies.

## Verify it actually works

```bash
source acme-corp.env
curl -X POST http://localhost:5292/api/partner/token \
  -H "Content-Type: application/json" \
  -H "X-Partner-Public-Key: $PUBLIC_KEY_ONELINE" \
  -d "{\"PartnerId\":\"$PARTNER_ID\",\"PartnerSignature\":\"$PARTNER_SIGNATURE\"}"
# → {"accessToken":"...","tokenType":"Bearer","scope":"...","expiresAt":"..."}
```

Then use that `accessToken` as `X-Partner-Token`, plus an `X-Scope` header
matching one of the partner's granted scopes, against
`/api/backoffice/auth/login`, `/api/publicsite/auth/register`, or
`/api/publicsite/auth/login` on `Identity.WebApi` (port 5292).

## Gotchas

- **The generator itself must build against this repo's current
  `CmsBlazor.Security` project** (it's a `ProjectReference`, not a
  standalone script) — run it from the repo root so the relative path in
  `partner-gen.csproj` resolves.
- **Don't commit a generated script containing a real (non-dev) partner's
  credentials to git.** The SQL embeds the partner's actual `PublicKeyPem`/
  `EncryptedPrivateKeyPem`/`PartnerSignature` — treat it the same as any other
  live secret in this repo (see `Architecture.md`'s risk table on the
  already-flagged live Azure Storage key for the standard this repo holds
  itself to).
- **Rotation/deactivation already has a real API** — don't hand-edit a
  partner row to change its key or `Scopes`. Use
  `POST /api/partners/v1/{id}/rotate` (regenerates the keypair, invalidates
  the old credential immediately) or `POST /api/partners/v1/{id}/status`
  (deactivates), both `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]` on
  `BackOffice.WebApi`. This skill is for *creating* a new partner outside
  that API (e.g. for local dev/testing without standing up an authenticated
  Admin session first) — for anything already provisioned, use the real API.
