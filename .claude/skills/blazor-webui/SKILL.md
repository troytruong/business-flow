---
name: blazor-webui
description: Work on either Blazor front-end — CmsBlazor.BackOffice.WebUI (admin console) or CmsBlazor.PublicSite.WebUI (consumer site). Covers the zero-project-reference HTTP-client architecture, local DTOs, partner vs user tokens, cookie sign-in via minimal-API form posts, interactive vs static pages, SignalR client, config, and Dockerfile constraints. Use when adding or changing a page, an API client method, a DTO, login/register/logout, or front-end wiring.
---

Both are **Blazor Web Apps, Interactive Server render mode**, and near-mirrors: same folder layout
(`Components/{Layout,Pages}`, `Endpoints`, `Models`, `Options`, `Services`), same service shapes.
When you change one, check the other.

## Architecture rules

- **Zero `ProjectReference`s — by design.** They are HTTP clients of the WebApis like any third
  party. JSON contracts are re-declared as local DTOs in `Models/` (`ApiEnvelope.cs` mirrors
  `BaseApiResponse<T>` / the paginated envelope for success, and `ApiProblem` — the
  ValidationProblemDetails every error is — whose `ToMessage()` is what a page shows). Every API
  list is paginated: a client method that hands a page the whole list (pickers, ledgers) reads one
  page of `ListPageSize` (500) rows — `BackOfficeApiClient.GetListAsync<T>` — and returns `Items`. The duplication *is* the architecture; don't
  "de-duplicate" with a reference.
- **Nothing catches contract drift at compile time.** Any API change (route, shape, query param)
  must update the matching `Models/*Dto` and `Services/*ApiClient.cs` in the same change.
- NuGet: `System.IdentityModel.Tokens.Jwt` (both) and `Microsoft.AspNetCore.SignalR.Client`
  (PublicSite, for export/invite pushes). Add others only with a real need.
- `<Nullable>enable</Nullable>` here — `string?`/`T?` are expected.
- API base URLs come from the `CmsApi` config section; named `HttpClient`s in `HttpClientNames`.

## Two tokens — never merge them

| | Represents | Lifetime | Used for |
| --- | --- | --- | --- |
| `PartnerTokenClient` | the **app's own** partner credential (`Partner:*` config) | **singleton**, caches one RS256 token; built on `IHttpClientFactory` + a **named** client (a typed client is transient and would lose the cache) | `login`, `register`, OTP/password actions (`X-Partner-Token` + `X-Scope`) — see `partners` |
| `CurrentAdminAccessor` / `CurrentConsumerAccessor` | the **signed-in human** | scoped; reads the user's JWT from the auth cookie's claims | every `BackOfficeApiClient` / `PublicSiteApiClient` call — the token is an explicit method parameter, never cached in a client |

Auth-flow clients: `AdminAuthApiClient`, `ConsumerAuthApiClient`. When sending the partner PEM in
`X-Partner-Public-Key`, collapse newlines to spaces (Kestrel rejects multi-line header values).

## Sign-in

- Auth is a **cookie** (`CookieAuthenticationDefaults`) with the API JWT, refresh token, display
  name, roles and `MustChangePassword` stored as claims (`AdminClaimTypes` / `ConsumerClaimTypes`).
- Sign-in/out/register happen in **minimal-API form-post endpoints**, `Endpoints/AccountEndpoints.cs`
  (`POST /account/login`, `/account/logout`; PublicSite also `/account/register`), because cookie
  sign-in needs the real request `HttpContext`, which a Blazor circuit doesn't have. Add new auth
  actions there.
- Pages posting to them stay static forms. Exception: `PublicSite/Register.razor` and
  `ForgotPassword.razor` are `InteractiveServerRenderMode(prerender: false)` for their OTP steps; the
  final registration step is still a real `<form method="post" action="/account/register">`
  (see `consumer-registration-verification`).
- Unchecked checkboxes are **absent** from the posted form (not `"false"`).
- PublicSite `MainLayout` redirects to `/change-password` while `MustChangePassword` is set.
- Interactive pages that must leave the circuit use `Nav.NavigateTo(url, forceLoad: true)`.

## Pages (current)

- BackOffice: `Dashboard`, `Pages`, `Users`, `Consumers` (roles, reset, consents, credits,
  *Sell credits*), `Partners`, `SupportCatalogue`, `CatalogueImports`, `MyBudget` (every account),
  the product catalogue (`Products`, `ProductTypes`, `UnitTypes`, `Attributes`, `Currencies`),
  `Login`.
- PublicSite: `Dashboard`, `EstimateTool` (shows the estimation's credit price + available
  credits), `MyEstimates`, `EstimateDetail`, `EstimateInviteDecline`, `BuyCredits`, `Profile`,
  `Register`, `Login`, `ForgotPassword`, `ResetPassword`, `ChangePassword`, `Help`, `UsefulLinks`.
- Neither UI offers deleting an estimation — there is no such endpoint.

## Build & run

- Ports: BackOffice 5083/7041, PublicSite 5063/7156 (`dotnet run`); in Docker 5064 / 5063.
- **Keep the Dockerfiles' single full-source `dotnet publish`.** The usual
  "copy csproj → restore → copy source → publish --no-restore" split bakes a static-web-assets
  manifest without `_framework/blazor.web.js`, silently killing all interactivity.
- UI checks: run the stack (`up-cmsblazor`) and exercise the page in a browser; say so explicitly
  if you couldn't.

## Tests

`tests/CmsBlazor.BackOffice.WebUI.Tests` (bUnit, fake `HttpMessageHandler`, no browser/Docker) —
e.g. `SupportCatalogueTests.cs`, `ProductsTests.cs`, `MyBudgetTests.cs` (catalogue pages share
`FakeCatalogueApi`/`CatalogueTestContext`). There is no PublicSite bUnit project.
