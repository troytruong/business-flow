---
name: consumers
description: Work on consumer (ConsumerIdentityEntity) management — the BackOffice Consumers admin feature (CRUD, ClientId generation, admin reset-password with emailed temporary password, set role among the three NDIS consumer roles) and the PublicSite ConsumerProfile self-service endpoints. Use when changing consumer admin actions, consumer roles, ClientId, the consumer profile page, or Consumers.razor. Consents and credits have their own skills (consumer-consents, consumer-credits).
---

## Model

- `ConsumerIdentityEntity` (`Database.ConsumerIdentity`, `consumer."AspNetUsers"`), soft-deletable,
  with `FullName`, `ClientId`, `MustChangePassword`, `TemporaryPasswordExpiresAt`, navigations
  `Roles`, `Consents`. Repository is `IConsumerRepository` (named for the concept), plus
  `IConsumerRoleRepository`, both on `IConsumerUnitOfWork<TUserIdentity>` with BackOffice and
  PublicSite implementations.
- **`ClientId`** (unique, max 32) = `ATS-{UTC yyyyMMddHHmmss}-{6 digits}` from the Postgres sequence
  `consumer."ConsumerClientIdSequence"` (bounded to 999999, `CYCLE`). Generate it with
  `IConsumerRepository.GenerateNextConsumerClientIdAsync(ct)` in handlers (the one extra member on
  any repository), or `ConsumerIdentityDbContext.GenerateNextConsumerClientIdAsync()` in
  Identity.WebApi. Set it once, before insert; never change it.
- **Roles**: `ConsumerRoles` (`PublicSite.Security/Enums`) — `NDISParticipant`, `NDISProvider`,
  `NDISSupportCoordinator`. A consumer holds **exactly one** at a time. BackOffice validates
  against `SetConsumerRoleRequest.AssignableRoles` (its `[AllowedValues]` annotation).

## BackOffice admin — `BusinessCommands/BackOffice/Consumers`, `ConsumersController`

Route `api/consumers/v1`, class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`.

| Action | Handler | Notes |
| --- | --- | --- |
| `GET`, `GET {id}` | `GetConsumersQuery`, `GetConsumerByIdQuery` | `GetById` also returns `Consents` (current status) — list rows never do |
| `POST` | `CreateConsumerCommand` | hashes via `IPasswordHasher<ConsumerIdentityEntity>` (no `UserManager` in BackOffice); new consumers get `NDISParticipant`; records **no** consents |
| `PUT {id}`, `DELETE {id}` | `UpdateConsumerCommand`, `DeleteConsumerCommand` | delete is soft |
| `POST {id}/reset-password` | `ResetConsumerPasswordCommand` | sets `MustChangePassword` + `TemporaryPasswordExpiresAt` (+3 days), password policy is `[PasswordPolicy]` on the request (the same rules Identity enforces); emails `Templates/EmailContents/TemporaryPassword.html` **after** the transaction commits, in its own try/catch (an email failure must not report the committed reset as failed) |
| `PUT {id}/role` | `SetConsumerRoleCommand` | load tracked with `Include(Roles)`, remove any assignable role, add the target, save — via the `Roles` skip-navigation, not `UserManager` |
| `.../consents/history` | see `consumer-consents` | |
| `GET .../credits`, `GET .../credits/history` | see `consumer-credits` | read-only — no manual adjustment; credits are sold (`product-catalogue`) |

Password-flow context (login rejecting an expired temporary password, forced change): see
`consumer-password-flows`.

## PublicSite self-service — `BusinessCommands/PublicSite/ConsumerProfile`, `ConsumerProfileController`

Route `api/consumerprofile/v1`, class-level `[CmsPublicSiteAuthorize]`:
`GET` (`GetMyConsumerProfileQuery` — Id, ClientId, FullName, Email) and `PUT`
(`UpdateMyConsumerProfileCommand`, body `{ fullName }`, blank rejected). Always scoped to the
current consumer from `IIdentityContext<ConsumerIdentityEntity>`; identity fields are read-only.

## Front-ends & tests

- BackOffice: `Components/Pages/Consumers.razor` (list, role dropdown, reset form, detail modal with
  consents, credits and the *Sell credits* card). PublicSite: `Components/Pages/Profile.razor`.
- `tests/CmsBlazor.E2E.Tests/BackOffice/ConsumersControllerTests.cs`,
  `PublicSite/ConsumerProfileControllerTests.cs`. Tests that need a consumer to exist: admin-created
  via `POST /api/consumers/v1` is fine unless the test needs self-registration side effects
  (consents), in which case use `E2EFixture.RegisterConsumerViaEmailVerificationAsync`.
