---
name: consumer-password-flows
description: Work on consumer password flows — the 4-step self-service forgot-password OTP flow, signed-in change-password, BackOffice admin reset with a temporary password, and the forced change after an admin reset. Use when touching IConsumerPasswordResetService, the forgot/reset/change-password endpoints or pages, OTP emails, or temporary-password expiry.
---

Four distinct paths — don't conflate them:

| Flow | Endpoint(s) | Gate |
| --- | --- | --- |
| **Forgot password** (self-service) | `POST /api/publicsite/auth/forgot-password` → `forgot-password/verify-otp` → `reset-password/send-otp` → `reset-password` | one `[CmsPartnerAuthorize]` scope each: `publicsite.auth.forgotpassword`, `.forgotpassword.verify`, `.resetpassword.otp`, `.resetpassword` |
| **Change password** (signed in) | `PUT /api/publicsite/auth/change-password` | `[CmsPublicSiteAuthorize]` — no partner scope, no OTP; requires `CurrentPassword` |
| **Admin reset** | `POST /api/consumers/v1/{id}/reset-password` | `[CmsBackOfficeAuthorize(Admin)]` — see `consumers` |
| **Forced change after admin reset** | the change-password endpoint | `MustChangePassword` + `TemporaryPasswordExpiresAt` on the consumer |

## Forgot password — `PublicSite.Security/Services/ConsumerPasswordResetService.cs`

Auth infrastructure, **not** a CQRS handler; called from `Identity.WebApi`'s
`PublicSiteAuthController`. Two independent OTPs:

1. `RequestForgotPasswordOtpAsync` — emails a 6-digit OTP (5 min) **only** for a real account;
   silent no-op otherwise.
2. `VerifyForgotPasswordOtpAsync` — consumes the OTP, emails a reset **link** carrying an Identity
   reset token (15 min, `DataProtectionTokenProviderOptions.TokenLifespan`) to
   `PasswordReset:PublicSiteWebUiBaseUrl`/reset-password.
3. `RequestPasswordResetConfirmationOtpAsync` — the reset page validates the token (without
   consuming it) and emails a **second** OTP.
4. `ConfirmPasswordResetAsync` — consumes OTP #2, then `ResetPasswordAsync` with the token.

- **Steps 1 and 2 must respond identically whether or not the email is registered** — no account
  enumeration. Preserve this in any change.
- OTPs live in `ConsumerOtpEntity` (`consumer."ConsumerOtps"`): SHA-256 `CodeHash` only, `Purpose`
  (`ConsumerOtpPurpose.ForgotPasswordRequest` / `PasswordResetConfirmation`), `ExpiresAt`, `IsUsed`;
  compared in constant time; latest unused, unexpired row per `(Email, Purpose)` wins. Accessed via
  the explicit `DbSet` `ConsumerIdentityDbContext.ConsumerOtps` (no repository — this service sits
  below `DataExecutionQueries`).
- Emails: `PublicSite.Security/Templates/EmailContents/*.html` through
  `Extensions/EmailTemplateRenderer.cs`, sent with `IEmailSender`.
- Wiring: `AddConsumerPasswordReset(PasswordResetOptions)` in Identity.WebApi (needs SMTP).

## Temporary password / forced change

- Admin reset sets `MustChangePassword = true`, `TemporaryPasswordExpiresAt = now + 3 days`.
- `Login` rejects the temporary password once `TemporaryPasswordExpiresAt` passes, and returns
  `MustChangePassword` in `AuthTokenResponse`.
- `ChangePassword` checks `CurrentPassword`, replaces the password, clears both flags.
- WebUI: `AccountEndpoints` redirects to `/change-password` when `MustChangePassword`; `MainLayout`
  guards every page on the same claim.

## Front-end & tests

- PublicSite pages: `ForgotPassword.razor` (interactive, steps 1–2), `ResetPassword.razor`
  (steps 3–4), `ChangePassword.razor`; client methods in `Services/ConsumerAuthApiClient.cs`.
- Success path is a **function test** (`tests/CmsBlazor.E2E.Tests/PublicSite/FunctionTests/ConsumerPasswordResetServiceTests.cs`,
  `FakeEmailSender` captures the OTP); HTTP tests in `Identity/PublicSiteAuthControllerTests.cs`
  cover the generic response, wrong-code and wrong-scope paths plus the change-password round trip.
  `E2EFixture` can also read real emails through Mailpit (`WaitForOtpEmailAsync`) if a test ever
  needs to drive this flow over HTTP.
