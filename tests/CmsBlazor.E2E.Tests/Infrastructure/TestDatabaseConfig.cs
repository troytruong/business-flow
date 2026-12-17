namespace CmsBlazor.E2E.Tests.Infrastructure;

// Centralizes every Postgres setting E2EFixture and FunctionTestFixture use for their own
// throwaway Testcontainers instances -- one place to see, at a glance, that these values describe
// disposable test-only containers, never the persistent dev docker-compose stack (port 5433,
// databases cms_blazor/cms_backoffice/cms_consumer -- see docker-compose.yml) or a developer's
// native local Postgres (port 5432, same database names -- see each API's appsettings.json and
// DesignTimeDbContextFactory). Neither fixture reads a fixed host or port from here: Testcontainers
// always assigns a random free host port per run (see each fixture's own HostConnectionString
// helper), so there is nothing here that could collide with, or accidentally resolve to, a real
// database. The two database-name sets below only need to be distinct from EACH OTHER (so
// E2EFixture and FunctionTestFixture's containers never share names, though they don't share a
// container either) and distinct-looking from the real cms_blazor/cms_backoffice/cms_consumer
// names, as a second visual guard against ever pointing either fixture at something real.
internal static class TestDatabaseConfig
{
    public const string PostgresImage = "postgres:16";
    public const string Username = "postgres";
    public const string Password = "123456";
    public const int ContainerPort = 5432;

    // E2EFixture: one Testcontainers Postgres container shared (over a throwaway Docker network)
    // by the 3 API containers it also starts -- see E2EFixture's class comment.
    public const string CmsDatabase = "cms_blazor_test";
    public const string BackOfficeIdentityDatabase = "cms_backoffice_test";
    public const string ConsumerIdentityDatabase = "cms_consumer_test";

    // FunctionTestFixture: its own separate Testcontainers Postgres container -- no Docker network,
    // no API containers, just a bare in-process ServiceCollection (see FunctionTestFixture's class
    // comment). "_direct" distinguishes these from E2EFixture's "_test" set purely for readability
    // when both happen to show up in the same `docker ps`/log output -- the two fixtures never share
    // a container, so nothing actually depends on the names differing.
    public const string FunctionTestCmsDatabase = "cms_blazor_direct";
    public const string FunctionTestBackOfficeIdentityDatabase = "cms_backoffice_direct";
    public const string FunctionTestConsumerIdentityDatabase = "cms_consumer_direct";
}
