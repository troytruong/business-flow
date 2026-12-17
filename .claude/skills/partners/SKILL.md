---
name: partners
description: Work on CmsBlazor's partner (machine-to-machine, RS256) authentication and the BackOffice Partners admin feature — token issuance at POST /api/partner/token, CmsPartnerAuthorize scopes, per-partner RSA keypairs, create/rotate/status. Use when adding a partner-gated endpoint or scope, changing partner token logic, or changing the Partners CRUD/rotate/status feature. To generate a partner row as SQL, use generate-partner-sql instead.
---

## Model

- `PartnerEntity` (`Database.BackOfficeIdentity`, table `backoffice."Partners"`): `PartnerId`
  (unique, external key), `PartnerSignature` (unique — the bearer credential), `SecretHash`,
  `PublicKeyPem` (SPKI), `EncryptedPrivateKeyPem` (PKCS#8), `Name`, `Scopes` (space-delimited),
  `IsActive`, soft-deletable, `IAuditable`.
- **Each partner has its own RSA keypair.** The private key is encrypted with
  `HMAC-SHA256(PartnerJwt:PrivateKeyPepper, SecretHash)` — never `SecretHash` alone, so a DB-only
  read can't decrypt it (`PartnerTokenService.DerivePemPassphrase`).
- `PartnerSignature` = RSA-SHA256 (PKCS#1 v1.5, base64) over `"{PartnerId}:{SecretHash}"`, issued
  once at provisioning and replayed on every token request; it never expires.
- Config `PartnerJwt`: `Issuer`, `Audience`, `AccessTokenExpirationMinutes`, `PrivateKeyPepper`.
  **Both `BackOffice.WebApi` and `Identity.WebApi` register `AddPartnerSecurityServices` and their
  peppers must be byte-identical** — a mismatch creates rows that fail only at token issuance.

## Token issuance — `Identity.WebApi/Controllers/PartnerAuthController.cs`

`POST /api/partner/token`, body `{ PartnerId, PartnerSignature }`, header `X-Partner-Public-Key`
(PEM with newlines collapsed to spaces). `VerifyPartnerCredentials` requires: header key equals
stored `PublicKeyPem` (DER-normalised), signature equals stored value (constant-time), and
`RSA.VerifyData` over `"{PartnerId}:{SecretHash}"` succeeds. Token is signed with that partner's own
private key; `scope` claim = `PartnerEntity.Scopes`. Talks to `BackOfficeIdentityDbContext`
directly (not CQRS).

## Gating an endpoint — `Security/Middlewares/CmsPartnerAuthorizeAttribute.cs`

`[CmsPartnerAuthorize("scope")]` reads the token from `X-Partner-Token` or `Authorization: Bearer`,
reloads the partner (`IsActive` re-checked per request — deactivation kills live tokens), validates
against its `PublicKeyPem`, then requires the scope in **both** the token's `scope` claim and the
`X-Scope` request header (403 otherwise).

Adding a new scope means **also granting it** to every partner that must call it: the WebUI
partners in `src/CmsBlazor.Core/Sql/Partners/create_webui_partners.sql` (fresh DBs only — the
insert is `ON CONFLICT DO NOTHING`, existing rows need an update migration) and the E2E partner
in `tests/E2ESeedData/seed-e2e-partner.sql`. Reusing an existing scope avoids this; do so when
the new action is a step of the same operation (e.g. `register/send-otp` uses
`publicsite.auth.register`).

## Partners admin — `BusinessCommands/BackOffice/Partners`, `BackOffice.WebApi/Controllers/PartnersController.cs`

Route `api/partners/v1`, class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`, keyed by
the string `{partnerId}` (never the internal Guid):
`GET`, `GET {partnerId}`, `POST` (provision), `PUT {partnerId}` (Name/Scopes only),
`DELETE {partnerId}` (soft), `POST {partnerId}/rotate`, `POST {partnerId}/status` (toggle `IsActive`).

- Handlers: `BaseHandler<PartnerItemResult, PartnerResponse>`; Create/Rotate use
  `BaseHandler<PartnerCredentialItemResult, PartnerCredentialResponse>`; list uses
  `BasePaginatedHandler`. Data via `IBackOfficeUnitOfWork<BackOfficeIdentityEntity>.PartnerRepository`;
  keypairs via injected `IPartnerTokenService.GeneratePartnerKeyPair`.
- **Two response shapes on purpose**: `PartnerItemResult` never carries `PartnerSignature`;
  only `PartnerCredentialItemResult` (create/rotate, `.ToCredentialItemResult()`) reveals it once.
- Rotate regenerates keypair + signature and invalidates the old credential immediately — the
  remediation for a leak.
- Never add a class-level `[AllowAnonymous]` to `PartnersController`.

## The WebUIs as partners

`backoffice-webui` / `public-site-webui` rows (seeded by `SeedWebUiPartners`) pair with each
WebUI's `Partner:*` config — regenerate both together (see `generate-partner-sql`,
`run-cmsblazor`'s partner tooling). WebUI side: `blazor-webui` (`PartnerTokenClient`).

## Tests

`tests/CmsBlazor.E2E.Tests/BackOffice/PartnersControllerTests.cs` (one round-trip fact across
create → get → list → rotate → status → delete — extend it for new actions) and
`Identity/PartnerAuthControllerTests.cs`.
