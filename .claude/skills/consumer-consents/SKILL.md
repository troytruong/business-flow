---
name: consumer-consents
description: Work on consumer consents — the ConsumerConsent current-state table, one append-only history table per consent type (AdminContact, PrivacyPolicy), OptIn/OptOut status, InteractionDate, how registration records consents, and the admin consent-history endpoint/UI. Use when adding a consent type, changing consent recording, or changing how admins view consents.
---

## Model (`Database.ConsumerIdentity`)

- `ConsumerConsentType`: `AdminContact`, `PrivacyPolicy`. `ConsumerConsentStatus`: `OptIn`, `OptOut`.
  Both enums carry `[JsonConverter(typeof(JsonStringEnumConverter))]`.
- **`ConsumerConsentEntity`** (`ConsumerConsents`) — CURRENT state only: one row per
  `(ConsumerId, ConsentType)` (unique index), upserted in place, FK → `AspNetUsers` cascade;
  navigation `ConsumerIdentityEntity.Consents`.
- **One append-only history table per consent type**: `ConsumerAdminContactConsentHistoryEntity`
  (`ConsumerAdminContactConsentHistories`), `ConsumerPrivacyPolicyConsentHistoryEntity`
  (`ConsumerPrivacyPolicyConsentHistories`), both deriving from the **unmapped** abstract
  `ConsumerConsentHistoryEntityBase` (`ConsumerId`, `Status`, `InteractionDate`); FK straight back
  to the consumer. Deliberately **not** one shared table with a discriminator.
- **`InteractionDate`** (current + history) = when the consumer made the choice, distinct from
  `CreatedDate`/`ModifiedDate` (when the row was written). Pre-existing rows were backfilled from
  `CreatedDate` (`AddConsumerConsentInteractionDate`).
- Explicit `DbSet`s exist for these three because `Identity.WebApi` writes them directly.

## Writing consents

- Only writer today: `Identity.WebApi` `PublicSiteAuthController.Register` →
  `RecordInitialConsent(consumerId, type)` adds the current row **and** the matching history row
  (status `OptIn`, `InteractionDate = CreatedDate = now`) for each type, then one
  `SaveChangesAsync`. Registration 400s unless both `AllowAdminContact` and `AcceptPrivacyPolicy`
  are true.
- BackOffice-created consumers (`POST /api/consumers/v1`) get **no** consent rows.
- Any future change of a consent (opt-out etc.) must update the current row **and** append a new
  history row in the same transaction — never mutate or delete history.

**Adding a consent type** = enum member + new leaf `Consumer<Type>ConsentHistoryEntity` + its
`ToTable`/FK/index config + migration + (BackOffice) execution/repository/registration + include
it in the history query's merge + UI display name + register-form checkbox if required at signup.

## Reading — BackOffice

- `GET /api/consumers/v1/{id}` (`GetConsumerByIdQueryHandler`) `Include(u => u.Consents)` and maps
  `ConsumerItemResult.Consents` (`ConsentType`, `Status`, `InteractionDate`, `LastUpdatedDate`).
- `GET /api/consumers/v1/{id}/consents/history` (`GetConsumerConsentHistoryQueryHandler`) merges
  both history tables into one list sorted by `ChangedDate` desc; 404 for unknown consumer, `[]`
  for none. It **materializes each table (`ToListAsync`) before** mapping `Status.ToString()` —
  that call can't be translated inside the server-side `Select`.
- The two history repositories are **BackOffice-only** and injected **directly** into the handler
  (read-only, no transaction needed) — not on `IConsumerUnitOfWork`.
- Response: `ConsumerConsentHistoryResponse : BaseApiResponse<…>` with a plain list `Data`.

## Front-end & tests

- `BackOffice.WebUI/Components/Pages/Consumers.razor` detail modal: consent badges + lazy,
  toggle-to-expand history table (`GetConsumerConsentHistoryAsync` on first expand).
- `PublicSite.WebUI/Components/Pages/Register.razor`: the two required checkboxes.
- `tests/CmsBlazor.E2E.Tests/BackOffice/ConsumersControllerTests.cs` registers via
  `E2EFixture.RegisterConsumerViaEmailVerificationAsync` (consents only exist for self-registered
  consumers) and asserts both endpoints; `Identity/PublicSiteAuthControllerTests.cs` covers the
  missing-consent 400s.
