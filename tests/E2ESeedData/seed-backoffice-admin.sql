-- Bootstraps the first BackOffice Admin user + role, plus the other 4 BackOfficeRoles enum
-- members (Editor/Author/Contributor/Subscriber) so UsersController's role-assignment actually
-- has something to assign -- CreateUserCommandHandler rejects any role name that isn't already
-- a row in AspNetRoles ("Roles not found: X"). There is no self-registration for BackOffice (by
-- design -- see CLAUDE.md), and cms_backoffice starts with zero users/roles, so someone has to
-- exist before UsersController's [CmsBackOfficeAuthorize(Admin)] endpoints can ever be called.
-- Password hash generated via the real Microsoft.AspNetCore.Identity.PasswordHasher<T> -- not a
-- placeholder.
--
-- Login: admin@ndispricingtool.local / Admin@12345
-- CHANGE THIS PASSWORD after first login -- there is no forced-reset flow.

INSERT INTO backoffice."AspNetRoles"
    ("Id", "Name", "NormalizedName", "ConcurrencyStamp", "IsDeleted", "DeletedAt", "DeletedBy", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('1a85acb0-24f8-4788-9381-8fb2f9f9bf7a', 'Admin', 'ADMIN', 'b02e2efd-fcdb-46a9-80aa-6edc52f2839f', false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Editor', 'EDITOR', gen_random_uuid()::text, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Author', 'AUTHOR', gen_random_uuid()::text, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Contributor', 'CONTRIBUTOR', gen_random_uuid()::text, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Subscriber', 'SUBSCRIBER', gen_random_uuid()::text, false, NULL, NULL, now(), NULL, NULL, NULL)
ON CONFLICT ("NormalizedName") DO NOTHING;

INSERT INTO backoffice."AspNetUsers"
    ("Id", "FullName", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed",
     "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed", "TwoFactorEnabled",
     "LockoutEnabled", "AccessFailedCount", "IsDeleted", "DeletedAt", "DeletedBy", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('dd7b7c75-276c-43ea-94e9-2e0aafd5ed8c', 'System Administrator', 'admin@ndispricingtool.local', 'ADMIN@NDISPRICINGTOOL.LOCAL', 'admin@ndispricingtool.local', 'ADMIN@NDISPRICINGTOOL.LOCAL', true,
     'AQAAAAIAAYagAAAAECrrqcRlrCgRYPF20HQ4E64N9vshRIR1a3UygKJeQscrqbn3HeYDL6aLBRqOEbcvyg==', '2F1EBB50DF7A4B09B5D5356DD2CE4114', '68e134ef-56c0-4141-8518-7853338455a2', false, false,
     true, 0, false, NULL, NULL, now(), NULL, NULL, NULL)
ON CONFLICT ("NormalizedUserName") DO NOTHING;

-- ON CONFLICT DO NOTHING here is safe specifically because both Ids above are hardcoded literals
-- shared with src/CmsBlazor.Core/Sql/Admin/create_backoffice_admin.sql's migration -- E2EFixture
-- runs EF migrations before this script, so on a fresh Testcontainers Postgres this link already
-- exists by the time this INSERT runs, and it's *this exact* row, not a same-role/different-user
-- collision. (A generic seed script without that guarantee should still fail loudly instead of
-- silently linking the wrong row -- this one just happens to know it can't.)
INSERT INTO backoffice."AspNetUserRoles" ("UserId", "RoleId")
VALUES ('dd7b7c75-276c-43ea-94e9-2e0aafd5ed8c', '1a85acb0-24f8-4788-9381-8fb2f9f9bf7a')
ON CONFLICT ("UserId", "RoleId") DO NOTHING;
