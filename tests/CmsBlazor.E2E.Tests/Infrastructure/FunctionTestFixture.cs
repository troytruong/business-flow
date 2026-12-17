using CmsBlazor.BackOffice.Security;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Options;
using CmsBlazor.Core.Behaviors;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Extensions;
using CmsBlazor.Integration.PuppeteerPdf;
using CmsBlazor.Integration.PuppeteerPdf.Extensions;
using CmsBlazor.Integration.SignalR.Interfaces;
using CmsBlazor.Integration.Smtp.Interfaces;
using CmsBlazor.PublicSite.Security;
using CmsBlazor.PublicSite.Security.Extensions;
using CmsBlazor.PublicSite.Security.Options;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Storage.Extensions;
using CmsBlazor.Storage.Options;
using DotNet.Testcontainers.Builders;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace CmsBlazor.E2E.Tests.Infrastructure;

// Lighter-weight sibling to E2EFixture: starts ONLY a Postgres container -- no API images/
// containers, no HTTP, no Hangfire dispatch -- and wires a bare ServiceCollection (the same
// pieces Program.cs registers, minus controllers/Swagger/JWT/CORS/Hangfire) so a test can resolve
// NDISSupportCatalogueImportProcessor directly and call ProcessAsync(importId) in-process. This
// exercises the processor's real EF Core/Postgres behavior (the FK-ordering bug this was written
// to catch was a DB-level issue, not an HTTP or Hangfire one) without the cost of building/
// starting all 3 API images.
//
// Deliberately its own xunit collection, not "E2E" -- it doesn't need, and shouldn't wait behind,
// the full 3-API Compose stack E2EFixture builds.
public sealed class FunctionTestFixture : IAsyncLifetime
{
    private PostgreSqlContainer _postgres = null!;
    private ServiceProvider _services = null!;
    private string _storageRootPath = string.Empty;

    public string RepoRoot { get; private set; } = string.Empty;

    // Singleton -- shared across every scope, same as it would be as a real DI singleton in
    // Program.cs. Emails from every test in this collection accumulate here for the run's
    // lifetime; look up by recipient (LastEmailTo) rather than assuming index/count.
    public FakeEmailSender EmailSender { get; private set; } = null!;

    public FakeEstimationExportNotifier ExportNotifier { get; private set; } = null!;

    public FakeEstimationSharingInviteNotifier InviteNotifier { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        RepoRoot = CommonDirectoryPath.GetGitDirectory().DirectoryPath;

        _postgres = new PostgreSqlBuilder(TestDatabaseConfig.PostgresImage)
            .WithDatabase(TestDatabaseConfig.FunctionTestCmsDatabase)
            .WithUsername(TestDatabaseConfig.Username)
            .WithPassword(TestDatabaseConfig.Password)
            .Build();
        await _postgres.StartAsync();
        await _postgres.ExecScriptAsync($"CREATE DATABASE {TestDatabaseConfig.FunctionTestBackOfficeIdentityDatabase};");
        await _postgres.ExecScriptAsync($"CREATE DATABASE {TestDatabaseConfig.FunctionTestConsumerIdentityDatabase};");

        var cmsConnectionString = HostConnectionString(TestDatabaseConfig.FunctionTestCmsDatabase);
        var backOfficeConnectionString = HostConnectionString(TestDatabaseConfig.FunctionTestBackOfficeIdentityDatabase);
        var consumerConnectionString = HostConnectionString(TestDatabaseConfig.FunctionTestConsumerIdentityDatabase);

        _storageRootPath = Path.Combine(Path.GetTempPath(), $"cms-import-processor-tests-{Guid.NewGuid():N}");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<CmsDbContext>(o => o.UseNpgsql(cmsConnectionString));
        services.AddDbContext<BackOfficeIdentityDbContext>(o => o.UseNpgsql(backOfficeConnectionString));
        services.AddDbContext<ConsumerIdentityDbContext>(o => o.UseNpgsql(consumerConnectionString));

        // Same registrations Program.cs makes for BackOffice.WebApi, minus JWT/token-issuance
        // pieces this test never touches. IHttpContextAccessor.HttpContext stays null throughout
        // -- BaseUnitOfWork.SaveChangesAsync already tolerates that (TryGetCurrentUser), the same
        // way a real Hangfire-dispatched job (no HttpContext either) does.
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddDataProtection();
        services.AddIdentityCore<BackOfficeIdentityEntity>()
            .AddRoles<BackOfficeRoleEntity>()
            .AddEntityFrameworkStores<BackOfficeIdentityDbContext>()
            .AddDefaultTokenProviders();
        services.AddScoped<IIdentityContext<BackOfficeIdentityEntity>, BackOfficeIdentityContext>();
        services.AddPostgresDataExecutionQueries<BackOfficeIdentityEntity>();
        services.AddLocalFileSystemStorage(new FileSystemStorageOptions { RootPath = _storageRootPath });
        services.AddScoped<NDISSupportCatalogueImportProcessor>();
        services.AddCampaignEngine();

        // Consumer-side (PublicSite) pieces -- mirrors AddPublicSiteSecurityServices's identity
        // registrations minus JWT. ConsumerIdentityContext.CurrentUser throws InvalidOperationException
        // with no HttpContext, same as BackOfficeIdentityContext -- TryGetCurrentUser already
        // tolerates that, so EstimationExportProcessor (which never reads CurrentUser itself, only
        // BaseUnitOfWork.SaveChangesAsync's audit stamping does) works the same way a real
        // Hangfire-dispatched job does.
        services.AddIdentityCore<ConsumerIdentityEntity>()
            .AddRoles<ConsumerRoleEntity>()
            .AddEntityFrameworkStores<ConsumerIdentityDbContext>()
            .AddDefaultTokenProviders();
        services.AddScoped<IIdentityContext<ConsumerIdentityEntity>, ConsumerIdentityContext>();
        services.AddPostgresDataExecutionQueries<ConsumerIdentityEntity>();
        services.AddPuppeteerPdfRendering(new PuppeteerPdfOptions());
        services.AddScoped<EstimationExportProcessor>();

        // MediatR, narrowed to the PublicSite Estimations handlers and running the same
        // data-validation behaviour as the hosts -- a command sent here passes its validation
        // handler first, exactly as over HTTP. Only DeclineEstimationSharingCommand is sent: like
        // the two processors above it never reads IIdentityContext<T>.CurrentUser (it's the one
        // deliberately anonymous Estimations action, keyed by InviteToken instead of a caller), so
        // it works here without an HttpContext.
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<DeclineEstimationSharingCommandHandler>();
            cfg.TypeEvaluator = t => t.Namespace?.StartsWith("CmsBlazor.BusinessCommands.PublicSite.Estimations") ?? false;
            cfg.AddOpenBehavior(typeof(CommandDataValidationBehavior<,>));
        });

        // InviteSharedConsumerCommandHandler enqueues this rather than calling it directly (see
        // EstimationSharingInviteProcessor's own comment) -- resolved directly here the same way
        // as EstimationExportProcessor above, bypassing Hangfire dispatch entirely.
        services.AddSingleton(new EstimationSharingOptions { PublicSiteWebUiBaseUrl = "http://localhost:5063" });
        services.AddScoped<EstimationSharingInviteProcessor>();

        // FunctionTestFixture is a bare ServiceCollection with no web host, so there's no real
        // SignalR Hub/IHubContext to resolve -- FakeEstimationExportNotifier stands in so
        // EstimationExportProcessorTests can assert a notification was sent (and to whom).
        services.AddSingleton<FakeEstimationExportNotifier>();
        services.AddSingleton<IEstimationExportNotifier>(sp => sp.GetRequiredService<FakeEstimationExportNotifier>());

        // Same reasoning, for EstimationSharingInviteProcessor's "Sent" push.
        services.AddSingleton<FakeEstimationSharingInviteNotifier>();
        services.AddSingleton<IEstimationSharingInviteNotifier>(sp => sp.GetRequiredService<FakeEstimationSharingInviteNotifier>());

        // Forgot-password (ConsumerPasswordResetService) -- FakeEmailSender captures what would
        // have been mailed so ConsumerPasswordResetServiceTests can pull the OTP/reset link back
        // out of it, since E2EFixture has no way to intercept a real email.
        services.AddSingleton<FakeEmailSender>();
        services.AddSingleton<IEmailSender>(sp => sp.GetRequiredService<FakeEmailSender>());
        services.AddConsumerPasswordReset(new PasswordResetOptions { PublicSiteWebUiBaseUrl = "http://localhost:5063" });

        _services = services.BuildServiceProvider();
        EmailSender = _services.GetRequiredService<FakeEmailSender>();
        ExportNotifier = _services.GetRequiredService<FakeEstimationExportNotifier>();
        InviteNotifier = _services.GetRequiredService<FakeEstimationSharingInviteNotifier>();

        using var migrationScope = _services.CreateScope();
        await migrationScope.ServiceProvider.GetRequiredService<CmsDbContext>().Database.MigrateAsync();
        await migrationScope.ServiceProvider.GetRequiredService<BackOfficeIdentityDbContext>().Database.MigrateAsync();
        await migrationScope.ServiceProvider.GetRequiredService<ConsumerIdentityDbContext>().Database.MigrateAsync();

        // The seeded WELCOME campaign rewards every new consumer; the campaign engine tests work with
        // campaigns of their own, so it's paused here -- as E2EFixture does over HTTP.
        var cms = migrationScope.ServiceProvider.GetRequiredService<CmsDbContext>();
        var now = DateTime.UtcNow;
        var welcome = await cms.Set<CampaignEntity>().SingleAsync(c => c.Code == "WELCOME");
        welcome.Status = CampaignStatus.Paused;
        cms.Set<CampaignStatusHistoryEntity>().Add(new CampaignStatusHistoryEntity
        {
            Id = Guid.NewGuid(),
            CampaignId = welcome.Id,
            Status = CampaignStatus.Paused,
            ChangedAt = now,
            CreatedDate = now
        });
        await cms.SaveChangesAsync();
    }

    // Each caller gets its own scope (its own DbContext instances), matching the per-request
    // scoping NDISSupportCatalogueImportProcessor actually runs under via Hangfire's activator.
    public IServiceScope CreateScope() => _services.CreateScope();

    public async Task DisposeAsync()
    {
        if (_services is not null) await _services.DisposeAsync();
        if (_postgres is not null) await _postgres.DisposeAsync();
        if (Directory.Exists(_storageRootPath)) Directory.Delete(_storageRootPath, recursive: true);
    }

    private string HostConnectionString(string database) =>
        $"Host={_postgres.Hostname};Port={_postgres.GetMappedPublicPort(TestDatabaseConfig.ContainerPort)};Database={database};Username={TestDatabaseConfig.Username};Password={TestDatabaseConfig.Password}";
}

[CollectionDefinition("FunctionTest")]
public sealed class FunctionTestCollection : ICollectionFixture<FunctionTestFixture>;
