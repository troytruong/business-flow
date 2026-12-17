DELETE FROM backoffice."AspNetUserRoles" WHERE "UserId" = 'dd7b7c75-276c-43ea-94e9-2e0aafd5ed8c';
DELETE FROM backoffice."AspNetUsers" WHERE "Id" = 'dd7b7c75-276c-43ea-94e9-2e0aafd5ed8c';
DELETE FROM backoffice."AspNetRoles" WHERE "NormalizedName" IN ('ADMIN', 'EDITOR', 'AUTHOR', 'CONTRIBUTOR', 'SUBSCRIBER');
