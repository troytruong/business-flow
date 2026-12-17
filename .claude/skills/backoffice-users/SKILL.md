---
name: backoffice-users
description: Work on the BackOffice admin Users feature — CRUD for BackOfficeIdentityEntity admin accounts and assigning/removing BackOffice roles (Admin, Editor, Author, Contributor, Subscriber). Use when changing admin user management, BackOffice role assignment, or the Users.razor admin page.
---

## Shape

- Entity/tables: `BackOfficeIdentityEntity` / `BackOfficeRoleEntity` in `Database.BackOfficeIdentity`
  (ASP.NET Identity tables `AspNetUsers`/`AspNetRoles` in schema `backoffice` — keep the framework
  table names). Repositories are named for the concept, not the entity —
  `IBackOfficeUserRepository`, `IBackOfficeRoleRepository` — on `IBackOfficeUnitOfWork<BackOfficeIdentityEntity>`,
  `BackOffices/` side only (never expose admin identity data to PublicSite).
- Feature: `src/CmsBlazor.BusinessCommands/BackOffice/Users/` — `CreateUserCommand`,
  `UpdateUserCommand`, `DeleteUserCommand`, `AssignRoleCommand`, `RemoveRoleCommand`,
  `GetUsersQuery` (paginated), `GetUserByIdQuery`; request annotations plus a
  `Validations/{Commands,Queries}/<Request>ValidationHandler` each (email free, roles exist, user exists).
- Controller: `BackOffice.WebApi/Controllers/UsersController.cs`, `api/users/v1`,
  class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`:
  `GET`, `GET {id}`, `POST`, `PUT {id}`, `DELETE {id}`, `POST {id}/roles` (body `{ role }`),
  `DELETE {id}/roles/{role}`.
- Roles: `BackOfficeRoles` enum (`BackOffice.Security/Enums`) — `Admin`, `Editor`, `Author`,
  `Contributor`, `Subscriber`; the 5 role rows and the bootstrap admin
  (`admin@ndispricingtool.local` / `Admin@12345`) are seeded by the `SeedBackOfficeAdmin` migration.

## Rules

- `UserItemResult` never includes `PasswordHash`.
- Role membership handlers load the user **tracked** with `Include(u => u.Roles)` and compose two
  repositories (`BackOfficeRoleRepository.Query` + `BackOfficeUserRepository.Query`) — reference
  implementation `AssignRoleCommandHandler`. Don't add a join method to either repository and
  don't reach for `RoleManager`/`UserManager` from a handler.
- Role names come from the enum; validate against it rather than accepting arbitrary strings.

## Front-end & tests

`BackOffice.WebUI/Components/Pages/Users.razor` via `BackOfficeApiClient`;
`tests/CmsBlazor.E2E.Tests/BackOffice/UsersControllerTests.cs` (covers the roles routes too).
