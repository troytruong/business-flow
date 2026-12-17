namespace CmsBlazor.E2E.Tests.Infrastructure;

// This suite is true E2E, but fully self-contained: E2EFixture builds the 3 API images if they're
// missing (via `docker compose build`), then uses Testcontainers to start a fresh postgres
// container plus one container per Web API from them, applies migrations and seed data, tears
// every container it started back down again, and finally removes all 5 images it touched
// (postgres, the 3 API images, Testcontainers' Ryuk reaper) -- all in DisposeAsync. There is no
// WebApplicationFactory/in-memory host and no external script or docker-compose file required.
// `dotnet test tests/CmsBlazor.E2E.Tests` is the entire workflow, needing only a running Docker
// daemon -- it works from a completely clean `docker images` on every run, and always leaves one
// behind too. Every run pays the (cached, so fast unless the API source changed) rebuild cost at
// the start and the Ryuk-container-wait cost at the end -- see the class comment on E2EFixture.
internal static class TestConfig
{
    // tests/E2ESeedData/seed-backoffice-admin.sql
    public const string SeededAdminEmail = "admin@ndispricingtool.local";
    public const string SeededAdminPassword = "Admin@12345";

    // tests/E2ESeedData/seed-e2e-partner.sql -- dedicated partner for this test suite (see
    // .claude/skills/generate-partner-sql), granted every auth-gating scope that exists today
    // (backoffice login, publicsite register/login, and the 4 forgot/reset-password actions).
    public const string PartnerId = "e2e-tests";
    public const string PartnerSignature =
        "AMc/ymkOz9qlWom2BBxgBKP4jhpb/hnlrhXTJZQbOKiIcNyQzTAG7QOSg7vDjeMB8CRC7HpeNnD6ZUbus+1behSyPPCHz9su5ErYqgzz0tiUUOD1S44fllq9q4lGGhxrFNmqP8EvhMZTKfDhu42t4kVOdeuP8iHYUahgeZtjIdq+3WmpK7FUxaTm3/2ODGzkkAelXwpfQKgqihBoKKIq1FZSIqGXoSLcrm5j1mW8B7UoAesZwtmdCl6Ey/USlfjBOajMKK+yWt2LmAC4x192pU5aTuhfy2dE4ukilRcslYtraWA0DYdh1mHIKaosafNBOOai7IirIcPiGeLZ9sGXlw==";

    // X-Partner-Public-Key must be a single physical header line -- collapse the PEM's newlines to
    // spaces (Kestrel rejects raw embedded newlines; .NET's PEM parser tolerates this on receipt).
    public const string PartnerPublicKeyOneLine =
        "-----BEGIN PUBLIC KEY----- MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtoHOGe/ImIlPGvbiSZYG daGuDDHTaG8mCY5wmusx0wek7BoGsji1bluUPg2gk/izjOE92DrOE9ocndfqHAIF iXcjuktIVlALEmWNPue9U6Ff3/bDbDgYIAOdCwU7PZxPCQr0tHoG+brHOZUzb3km xBlUviOcwJnhOlc85xf0LOrGWikcskIR7FG9FT82m+1o9J3ncYieHuF9y2o8JrA0 BvgAXO3KrM47/bBCLaHDkK1AC978LBoWmoJSzxF81Cn0QDA7c9Yno1qYj941ESnL YwXTwuS01+mtuZ0+/xWK6tjTnVK4y9H0IiBlKdvvJOgtxOyH+H4BRyVjQ36CuU3p 6wIDAQAB -----END PUBLIC KEY-----";
}
