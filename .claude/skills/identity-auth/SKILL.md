---
name: identity-auth
description: Work on CmsBlazor's user authentication — per-domain HS256 JWTs, the Cms{BackOffice|PublicSite}AuthorizeAttribute gates, token services, refresh/revoke, role claims, and the Identity.WebApi auth controllers. Use when adding/changing an Identity auth action, protecting a controller or action, adding a role, or touching token issuance or validation.
---

User auth and partner auth are **separate systems** — for machine-to-machine partner tokens see
the `partners` skill.

## Pieces

| Piece | Location |
| --- | --- |
| Shared base token service (claims, HS256 signing, refresh generation, `HashToken`) | `src/CmsBlazor.Security/Abstracts/BaseTokenService.cs` |
| Shared authorize base (auth + issuer/audience pinning + optional roles + `[AllowAnonymous]`) | `src/CmsBlazor.Security/Abstracts/BaseCmsAuthorizeAttribute.cs` |
| Domain token services | `BackOffice.Security/Services/TokenService.cs`, `PublicSite.Security/Services/TokenService.cs` (adds `full_name`) |
| Domain attributes | `BackOffice.Security/Middlewares/CmsBackOfficeAuthorizeAttribute.cs`, `PublicSite.Security/Middlewares/CmsPublicSiteAuthorizeAttribute.cs` |
| Role enums (single source of role names) | `BackOffice.Security/Enums/BackOfficeRoles.cs`, `PublicSite.Security/Enums/ConsumerRoles.cs` |
| Current user in business code | `IIdentityContext<TUserIdentity>` (`BackOfficeIdentityContext`, `ConsumerIdentityContext`) |
| Multi-issuer JWT validation | `AddJwtAuthentication(params BaseJwtOptions[])` (Identity.WebApi accepts both issuers) |
| Config | `Jwt:BackOffice`, `Jwt:PublicSite` sections (distinct SecretKey/Issuer/Audience) |

## Identity.WebApi controllers

| Controller | Route | Actions |
| --- | --- | --- |
| `BackOfficeAuthController` | `api/backoffice/auth` | `login` (`[CmsPartnerAuthorize("backoffice.auth.login")]`), `refresh`, `revoke` (`[CmsBackOfficeAuthorize]`) |
| `PublicSiteAuthController` | `api/publicsite/auth` | `register/send-otp`, `register/verify-otp`, `register`, `login`, the four forgot-password actions (each `[CmsPartnerAuthorize(...)]`); `refresh`, `revoke`, `PUT change-password` (`[CmsPublicSiteAuthorize]`) |
| `PartnerAuthController` | `api/partner` | `POST token` only — see `partners` |

Class level on the two user-auth controllers is **only** `[ApiController]`, `[Route]`,
`[EnableRateLimiting("auth")]` (fixed window, partitioned by token `jti` or client IP).
Attributes go **per action**. There is **no** `[AllowAnonymous]` on them: an action with no
`Cms*Authorize` is already anonymous (no global filter), and a class-level `[AllowAnonymous]`
would silently disable `refresh`/`revoke` protection via aggregated endpoint metadata.
`PartnerAuthController`'s class-level `[AllowAnonymous]` is safe only because it has one action.

These controllers talk to `UserManager`/the identity `DbContext`s directly — Identity.WebApi does
not reference `BusinessCommands`, so there are no MediatR handlers here. Register-specific rules:
`consumer-registration-verification`, `consumer-consents`; password actions:
`consumer-password-flows`.

## Rules

- Protect every BackOffice/PublicSite controller with the domain attribute at class level:
  `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin, BackOfficeRoles.Editor)]` = any listed role;
  `[CmsPublicSiteAuthorize]` with no roles = any authenticated consumer.
- A per-action `[AllowAnonymous]` safely overrides a class-level `Cms*Authorize` for that action
  only (precedent: `EstimationController`'s `shared-consumers/decline`).
- Never hardcode role/issuer/audience strings — the attribute reads `JwtOptions` from DI; roles come
  from the enums. Adding a role = enum member + seeded role row in the matching identity DB.
- Role claims are emitted **one per role** (`ClaimTypes.Role`) so `IsInRole` works — don't collapse
  them into one comma-joined claim.
- Refresh tokens are stored **SHA-256 hashed** (`HashToken`) in `AspNetUserTokens`
  (provider `CmsBlazor`, name `RefreshToken`), rotated on refresh, removed on revoke.
- A new domain gets its own sealed `Cms*AuthorizeAttribute : BaseCmsAuthorizeAttribute` and token
  service subclass — don't reimplement JWT handling.
- Business code resolves the user via `IIdentityContext<T>`, never `HttpContext`; in code a
  background job can reach, don't call `CurrentUser` (it throws without an `HttpContext`).

## Tests

`tests/CmsBlazor.E2E.Tests/Identity/{BackOfficeAuth,PublicSiteAuth,PartnerAuth}ControllerTests.cs`.
Cover wrong-scope (403) and no-token (401) cases for new gated actions.
