---
name: consumer-registration-verification
description: Work on PublicSite consumer self-registration and its mandatory email-OTP verification — register/send-otp, register/verify-otp, the VerificationToken consumed by register, role and consent checks at registration, Register.razor's 3-step flow, and the Mailpit-backed E2E registration helper. Use when changing how consumers register or when a test needs a self-registered consumer.
---

`PublicSiteAuthController.Register` cannot create an account without proof the consumer owns the
email. All three actions are on `Identity.WebApi` `api/publicsite/auth`, all gated by the **same**
scope `[CmsPartnerAuthorize("publicsite.auth.register")]` (steps of one operation, so no new scope).

## Flow — `PublicSite.Security/Services/ConsumerRegistrationVerificationService.cs`

1. **`POST register/send-otp`** `{ email }` → `RequestRegistrationOtpAsync`. 400 "This email is
   already registered." if `FindByEmailAsync` finds an account (no enumeration concern here —
   `Register` already reveals duplicates). Otherwise emails a 6-digit OTP (5 min) using the shared
   `OtpCode.html` template.
2. **`POST register/verify-otp`** `{ email, otp }` → `VerifyRegistrationOtpAsync`. Consumes the OTP
   and returns `{ verificationToken }` — 32 random bytes hex, 30-minute expiry.
3. **`POST register`** `{ email, password, fullName, role, allowAdminContact, acceptPrivacyPolicy, verificationToken }`.
   Check order: role (∈ `Enum.GetNames<ConsumerRoles>()`) → both consents true → 
   `ConsumeRegistrationVerificationTokenAsync(email, token)` (one-shot, must match that exact email)
   → `UserManager.CreateAsync` → `AddToRoleAsync` → initial consents (see `consumer-consents`).
   Because of that order, bad-role / missing-consent tests don't need a real token.

- Codes/tokens are `ConsumerOtpEntity` rows with `ConsumerOtpPurpose.RegistrationEmailOtp` /
  `RegistrationEmailVerified`, `ConsumerId = null` (hence the nullable column,
  `MakeConsumerOtpConsumerIdNullable` migration). SHA-256 hashed, constant-time compare.
- Wiring: `AddConsumerRegistrationVerification()` in Identity.WebApi `Program.cs` (after SMTP).
- Returns `{ Id, Email }`; the WebUI then logs in immediately.

## Front-end — `PublicSite.WebUI`

- `Components/Pages/Register.razor` is `InteractiveServerRenderMode(prerender: false)` with three
  steps: email → OTP (in-circuit calls to `ConsumerAuthApiClient.RequestRegistrationOtpAsync` /
  `VerifyRegistrationOtpAsync`) → the details form, which is a **real**
  `<form method="post" action="/account/register">` carrying hidden `email` + `verificationToken`
  (cookie sign-in needs a real HTTP request).
- `Endpoints/AccountEndpoints.cs` `/account/register` reads the form (unchecked checkboxes are
  absent, not `"false"`) and calls `RegisterAndLoginAsync(..., verificationToken)`.
- `?email=` pre-fills step 1 (estimation-sharing invite links); `?message=` shows errors.

## Tests — real success path over HTTP

`E2EFixture` runs a throwaway **Mailpit** container, points identity-api's `Smtp__Host` at it, and
exposes:
- `WaitForOtpEmailAsync(email)` — polls Mailpit's API, extracts the OTP from `class="otp-code">`.
- `RegisterConsumerViaEmailVerificationAsync(email, password?, fullName?, role?, allowAdminContact?, acceptPrivacyPolicy?)`
  — the **only** way tests create a self-registered consumer; returns the new id.

Negative paths live in `Identity/PublicSiteAuthControllerTests.cs` (duplicate email at send-otp,
wrong OTP, unverified register, bad role, missing consent, wrong scope).
