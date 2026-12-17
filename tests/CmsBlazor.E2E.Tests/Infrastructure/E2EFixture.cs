using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;
using DotNet.Testcontainers.Networks;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace CmsBlazor.E2E.Tests.Infrastructure;

// Self-contained container ORCHESTRATION: starts a fresh postgres container, a throwaway Mailpit
// SMTP catcher, and one container per Web API, applies migrations + seed data, and hands out
// HttpClients pointed at the API containers' dynamically-assigned host ports. Everything this
// fixture starts is torn down in DisposeAsync -- Testcontainers also runs a "Ryuk" reaper
// container as a safety net, so containers get removed even if the test process is killed before
// DisposeAsync runs.
//
// Mailpit lets tests drive an OTP-email flow to REAL success over plain HTTP -- identity-api's own
// Smtp__Host is pointed at it (see StartApiContainerAsync's call site for identity-api below), and
// WaitForOtpEmailAsync polls Mailpit's own HTTP API to read back the OTP a real send-otp call just
// emailed, exactly like a consumer would from their inbox. RegisterConsumerViaEmailVerificationAsync
// is the one path every test needing "a freshly self-registered consumer" should use now that
// PublicSiteAuthController.Register hard-requires a verified email (see
// ConsumerRegistrationVerificationService) -- there is no way around that requirement any more,
// unlike the forgot-password flow's OTPs, which this fixture still never drives to a real success
// (see ForgotPassword_returns_a_generic_success_message_for_an_unknown_email's own comment) since
// nothing else in this suite requires it to.
//
// All 4 containers share one throwaway Docker network (_network) so the API containers can reach
// postgres by container-name resolution (alias "postgres", container port 5432) instead of via the
// host. No fixed host port either: postgres still publishes its port to the host (needed for the
// host-side `dotnet ef` migrations and seed script below, which run in this test process, not in a
// container, and so can't resolve the "postgres" network alias), but Docker picks a random free
// one -- there's nothing to collide with the dev docker-compose stack or a native local Postgres
// over. HostConnectionString reads that random port back via GetMappedPublicPort after StartAsync,
// while the API containers use PostgresConnectionString ("postgres:5432") over the shared network.
//
// Doesn't build images itself with Testcontainers (no ImageFromDockerfileBuilder) -- but it does
// make sure the 3 API images (stateless-cms-{backoffice,publicsite,identity}-api, the same ones
// the dev docker-compose.yml stack builds) exist before starting containers from them, invoking
// `docker compose build <service>` for whichever are missing. A bare
// `dotnet test tests/CmsBlazor.E2E.Tests` therefore works from a completely clean `docker images`
// -- there's no separate manual build step required, just a slower first run (or first run after
// the API source changed) while those images build.
//
// DisposeAsync also removes every image the run touched -- postgres, the 3 API images, and
// Testcontainers' own Ryuk reaper -- after all 4 containers above are gone, so a plain
// `dotnet test tests/CmsBlazor.E2E.Tests` leaves a fully clean `docker images` on its own; the
// next run just rebuilds them (fast, from Docker's layer cache, via EnsureImagesExistAsync).
// Ryuk's container isn't ours to dispose (Testcontainers starts it transparently with no reference
// exposed to fixture code) and, left alone, only stops itself once it detects this process
// disconnecting -- observed to take up to ~60s on this machine. Since everything it was watching
// for us is already gone by this point, RemoveAllImagesAsync disposes it directly (stop, then
// remove the container) instead of waiting for that self-detection, keeping the whole
// "build -> test -> clean up" cycle inside one fast `dotnet test` invocation with no external
// script needed.
public sealed class E2EFixture : IAsyncLifetime
{
    private const int ApiContainerPort = 8080;
    private const string PostgresNetworkAlias = "postgres";

    private const string MailpitImage = "axllent/mailpit:latest";
    private const string MailpitNetworkAlias = "mailpit";
    private const int MailpitHttpPort = 8025;

    // Image names docker-compose derives from this repo's directory name ("stateless-cms") and
    // each service's name in docker-compose.yml -- see EnsureImagesExistAsync, which builds
    // whichever of these are missing via `docker compose build <service>`.
    private const string BackOfficeApiImage = "stateless-cms-backoffice-api:latest";
    private const string PublicSiteApiImage = "stateless-cms-publicsite-api:latest";
    private const string IdentityApiImage = "stateless-cms-identity-api:latest";

    private static readonly Dictionary<string, string> ComposeServiceByImage = new()
    {
        [BackOfficeApiImage] = "backoffice-api",
        [PublicSiteApiImage] = "publicsite-api",
        [IdentityApiImage] = "identity-api",
    };

    private INetwork _network = null!;
    private PostgreSqlContainer _postgres = null!;
    private IContainer _mailpit = null!;
    private IContainer _backOfficeApiContainer = null!;
    private IContainer _publicSiteApiContainer = null!;
    private IContainer _identityApiContainer = null!;

    public HttpClient BackOfficeApi { get; private set; } = null!;
    public HttpClient PublicSiteApi { get; private set; } = null!;
    public HttpClient IdentityApi { get; private set; } = null!;
    private HttpClient Mailpit { get; set; } = null!;

    public string AdminAccessToken { get; private set; } = string.Empty;
    public string ConsumerAccessToken { get; private set; } = string.Empty;
    public string ConsumerEmail { get; private set; } = string.Empty;
    public Guid ConsumerId { get; private set; }
    public string PartnerAccessToken { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var repoRoot = CommonDirectoryPath.GetGitDirectory().DirectoryPath;

        await EnsureImagesExistAsync(repoRoot);

        _network = new NetworkBuilder().Build();
        await _network.CreateAsync();

        // No dependency on postgres/anything else, so this can start immediately -- identity-api's
        // Smtp__Host below points at it by network alias, same as docker-compose.yml's own dev
        // stack does for its mailpit service.
        _mailpit = new ContainerBuilder(MailpitImage)
            .WithNetwork(_network)
            .WithNetworkAliases(MailpitNetworkAlias)
            .WithPortBinding(MailpitHttpPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(MailpitHttpPort).ForPath("/api/v1/info")))
            .Build();
        await _mailpit.StartAsync();
        Mailpit = new HttpClient { BaseAddress = new Uri($"http://localhost:{_mailpit.GetMappedPublicPort(MailpitHttpPort)}") };

        // No fixed host port -- Docker assigns a random free one (still published to the host,
        // just not pinned to a specific number); GetMappedPublicPort/HostConnectionString below
        // read it back once postgres is actually running.
        _postgres = new PostgreSqlBuilder(TestDatabaseConfig.PostgresImage)
            .WithDatabase(TestDatabaseConfig.CmsDatabase)
            .WithUsername(TestDatabaseConfig.Username)
            .WithPassword(TestDatabaseConfig.Password)
            .WithNetwork(_network)
            .WithNetworkAliases(PostgresNetworkAlias)
            .Build();
        await _postgres.StartAsync();

        // WithDatabase only creates TestDatabaseConfig.CmsDatabase; the other two DbContexts each
        // own a separate database on this same instance (see CLAUDE.md) and need creating
        // explicitly. The dev docker-compose stack doesn't need an equivalent init script -- its
        // `migrate` service's EF Core migration bundles (docker/migrate/) auto-create their own
        // target database if it's missing.
        await _postgres.ExecScriptAsync($"CREATE DATABASE {TestDatabaseConfig.BackOfficeIdentityDatabase};");
        await _postgres.ExecScriptAsync($"CREATE DATABASE {TestDatabaseConfig.ConsumerIdentityDatabase};");

        await ApplyMigrationsAsync(repoRoot);
        await SeedDatabaseAsync(repoRoot);

        _backOfficeApiContainer = await StartApiContainerAsync(
            _network,
            BackOfficeApiImage,
            new Dictionary<string, string>
            {
                ["ConnectionStrings__PostgresConnection"] = PostgresConnectionString(TestDatabaseConfig.CmsDatabase),
                ["ConnectionStrings__BackOfficeIdentityConnection"] = PostgresConnectionString(TestDatabaseConfig.BackOfficeIdentityDatabase),
                ["ConnectionStrings__ConsumerIdentityConnection"] = PostgresConnectionString(TestDatabaseConfig.ConsumerIdentityDatabase),
                // No scheduled campaign run: one could move money in the middle of another test.
                // Campaign facts drive the engine themselves through POST /api/campaigns/v1/process.
                ["Campaigns__ProcessorCron"] = "never",
            },
            "/api/pages/v1");

        _publicSiteApiContainer = await StartApiContainerAsync(
            _network,
            PublicSiteApiImage,
            new Dictionary<string, string>
            {
                ["ConnectionStrings__PostgresConnection"] = PostgresConnectionString(TestDatabaseConfig.CmsDatabase),
                ["ConnectionStrings__ConsumerIdentityConnection"] = PostgresConnectionString(TestDatabaseConfig.ConsumerIdentityDatabase),
            },
            "/api/pages/v1");

        _identityApiContainer = await StartApiContainerAsync(
            _network,
            IdentityApiImage,
            new Dictionary<string, string>
            {
                ["ConnectionStrings__BackOfficeIdentityConnection"] = PostgresConnectionString(TestDatabaseConfig.BackOfficeIdentityDatabase),
                ["ConnectionStrings__ConsumerIdentityConnection"] = PostgresConnectionString(TestDatabaseConfig.ConsumerIdentityDatabase),
                // appsettings.Development.json already points Smtp:Host at "localhost" (meaning
                // this container itself) with the right port/EnableSsl for a plain SMTP catcher --
                // only the host needs overriding, to Mailpit's own network alias, same as
                // docker-compose.yml's dev stack does for its mailpit service.
                ["Smtp__Host"] = MailpitNetworkAlias,
            },
            "/api/partner/token");

        BackOfficeApi = new HttpClient { BaseAddress = new Uri($"http://localhost:{_backOfficeApiContainer.GetMappedPublicPort(ApiContainerPort)}") };
        PublicSiteApi = new HttpClient { BaseAddress = new Uri($"http://localhost:{_publicSiteApiContainer.GetMappedPublicPort(ApiContainerPort)}") };
        IdentityApi = new HttpClient { BaseAddress = new Uri($"http://localhost:{_identityApiContainer.GetMappedPublicPort(ApiContainerPort)}") };

        PartnerAccessToken = await GetPartnerTokenAsync();
        AdminAccessToken = await LoginBackOfficeAdminAsync();

        // The seeded WELCOME campaign gives every new consumer 200 credits. Paused here -- before this
        // fixture registers anyone -- so no test's consumer gets them unless a fact about it resumes it.
        WelcomeCampaignId = await FindWelcomeCampaignIdAsync();
        await PauseWelcomeCampaignAsync();

        ConsumerEmail = $"e2e-{Guid.NewGuid():N}@example.com";
        ConsumerId = await RegisterConsumerViaEmailVerificationAsync(ConsumerEmail);
        ConsumerAccessToken = await LoginConsumerAsync(ConsumerEmail);

        // Creating an estimation costs credits, and this consumer creates estimations all over the
        // suite -- fund it generously once, the way production does: an admin credit sale.
        await FundConsumerAsync(ConsumerId, 10_000m);
    }

    public async Task DisposeAsync()
    {
        BackOfficeApi?.Dispose();
        PublicSiteApi?.Dispose();
        IdentityApi?.Dispose();
        Mailpit?.Dispose();

        // Order doesn't matter for correctness (everything's about to be torn down regardless),
        // but stop the dependents before the database they depend on.
        if (_backOfficeApiContainer is not null) await _backOfficeApiContainer.DisposeAsync();
        if (_publicSiteApiContainer is not null) await _publicSiteApiContainer.DisposeAsync();
        if (_identityApiContainer is not null) await _identityApiContainer.DisposeAsync();
        if (_mailpit is not null) await _mailpit.DisposeAsync();
        if (_postgres is not null) await _postgres.DisposeAsync();

        // The network can't be removed while any container is still attached to it, so this has
        // to come after every container above is gone.
        if (_network is not null) await _network.DeleteAsync();

        await RemoveAllImagesAsync();
    }

    // Removes every image this run touched -- postgres, the 3 API images, and Testcontainers' Ryuk
    // reaper -- so a plain `dotnet test` leaves a fully clean `docker images` behind (the next run
    // just rebuilds them via EnsureImagesExistAsync, from Docker's layer cache). The 4 containers
    // above are already gone by this point, so postgres/API images can be removed immediately by
    // tag. Ryuk's own container is Testcontainers-managed with no reference exposed to this fixture
    // -- by design it only stops itself once it detects the TCP connection from this test process
    // has dropped, which doesn't happen until the process is exiting, well after DisposeAsync has
    // already returned. Since every container/resource it was watching for us is already disposed
    // above, there's nothing left for it to reap on our behalf, so this fixture disposes it itself
    // (stop, then remove the container) rather than waiting for its own idle/disconnect detection --
    // that wait was observed to take up to ~60s on this machine, so stopping it directly here keeps
    // the whole "build -> test -> clean up" cycle fast. Failures here are logged, not thrown -- a
    // cleanup problem must never mask a real test failure or fail an otherwise-passing run.
    private static async Task RemoveAllImagesAsync()
    {
        foreach (var image in new[] { TestDatabaseConfig.PostgresImage, MailpitImage, BackOfficeApiImage, PublicSiteApiImage, IdentityApiImage })
        {
            await RemoveDockerImageAsync(image);
        }

        await DisposeRyukContainerAsync();

        var ryukImageIds = await CaptureDockerOutputAsync("images", "--format", "{{.ID}}", "--filter", "reference=testcontainers/ryuk*");
        foreach (var id in ryukImageIds.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // On Docker Desktop with the containerd image store, `docker rmi testcontainers/ryuk:<tag>`
            // can fail with "No such image" even though that exact ref is what `docker images` just
            // printed -- removing by ID always works.
            await RemoveDockerImageAsync(id);
        }
    }

    private static async Task DisposeRyukContainerAsync()
    {
        var runningIds = await CaptureDockerOutputAsync("ps", "-q", "--filter", "name=testcontainers-ryuk-");
        foreach (var id in runningIds.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            await RunDockerCommandAsync("stop", id);
            await RunDockerCommandAsync("rm", id);
        }
    }

    private static async Task RemoveDockerImageAsync(string imageOrId)
    {
        if (string.IsNullOrWhiteSpace(imageOrId)) return;
        await RunDockerCommandAsync("rmi", imageOrId);
    }

    private static async Task<string> CaptureDockerOutputAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start docker.");
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output;
    }

    private static async Task RunDockerCommandAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start docker.");
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            Console.WriteLine($"==> Warning: 'docker {string.Join(' ', arguments)}' failed: {stderr.Trim()}");
        }
    }

    // Reached by the API containers over the shared Docker network, by container-name resolution
    // (PostgresNetworkAlias) and postgres's own container port -- see the class-level comment.
    private static string PostgresConnectionString(string database) =>
        $"Host={PostgresNetworkAlias};Port={TestDatabaseConfig.ContainerPort};Database={database};Username={TestDatabaseConfig.Username};Password={TestDatabaseConfig.Password}";

    // Builds whichever of the 3 API images aren't already present, via the same `docker compose
    // build` the dev stack uses -- not a Testcontainers ImageFromDockerfileBuilder, just a plain
    // subprocess call, so this stays a one-time cost per image (Docker's own layer cache makes
    // repeat builds with no source changes fast).
    private static async Task EnsureImagesExistAsync(string repoRoot)
    {
        var missingServices = new List<string>();
        foreach (var (image, service) in ComposeServiceByImage)
        {
            if (!await ImageExistsLocallyAsync(image))
            {
                missingServices.Add(service);
            }
        }

        if (missingServices.Count > 0)
        {
            await RunDockerComposeBuildAsync(repoRoot, missingServices);
        }
    }

    private static async Task RunDockerComposeBuildAsync(string repoRoot, IReadOnlyList<string> services)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            WorkingDirectory = repoRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("compose");
        startInfo.ArgumentList.Add("build");
        foreach (var service in services)
        {
            startInfo.ArgumentList.Add(service);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start docker.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"'docker compose build {string.Join(' ', services)}' failed (exit {process.ExitCode}).\n" +
                $"stdout: {await stdoutTask}\nstderr: {await stderrTask}");
        }

        await RunDockerBuildxHistoryCleanupAsync();
    }

    // Housekeeping only -- clears BuildKit's local build-record history (docker buildx history
    // ls/rm), not image layer cache, so this has zero effect on the images just built or on
    // anything the rest of the fixture does with them. Best-effort: an older Docker/buildx
    // without the `history` subcommand, or nothing to clear, must not fail test setup.
    private static async Task RunDockerBuildxHistoryCleanupAsync()
    {
        try
        {
            var startInfo = new ProcessStartInfo("docker")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            startInfo.ArgumentList.Add("buildx");
            startInfo.ArgumentList.Add("history");
            startInfo.ArgumentList.Add("rm");
            startInfo.ArgumentList.Add("--all");

            using var process = Process.Start(startInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        catch (Exception)
        {
            // Best-effort cleanup -- see summary above.
        }
    }

    private static async Task<bool> ImageExistsLocallyAsync(string image)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("image");
        startInfo.ArgumentList.Add("inspect");
        startInfo.ArgumentList.Add(image);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start docker.");
        await process.WaitForExitAsync();
        return process.ExitCode == 0;
    }

    private static async Task<IContainer> StartApiContainerAsync(INetwork network, string image, Dictionary<string, string> connectionStrings, string readinessPath)
    {
        var builder = new ContainerBuilder(image)
            .WithImagePullPolicy(PullPolicy.Never)
            .WithNetwork(network)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
            .WithPortBinding(ApiContainerPort, true)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request
                    .ForPort(ApiContainerPort)
                    .ForPath(readinessPath)
                    .ForStatusCodeMatching(_ => true)));

        foreach (var (key, value) in connectionStrings)
        {
            builder = builder.WithEnvironment(key, value);
        }

        var container = builder.Build();
        await container.StartAsync();
        return container;
    }

    private async Task ApplyMigrationsAsync(string repoRoot)
    {
        await RunDotnetEfDatabaseUpdateAsync(repoRoot, "CmsBlazor.Database.Cms", HostConnectionString(TestDatabaseConfig.CmsDatabase));
        await RunDotnetEfDatabaseUpdateAsync(repoRoot, "CmsBlazor.Database.BackOfficeIdentity", HostConnectionString(TestDatabaseConfig.BackOfficeIdentityDatabase));
        await RunDotnetEfDatabaseUpdateAsync(repoRoot, "CmsBlazor.Database.ConsumerIdentity", HostConnectionString(TestDatabaseConfig.ConsumerIdentityDatabase));
    }

    // Migrations run on the host (this test process), not in a container, so the container's
    // random host-published port (read back via GetMappedPublicPort, now that it's running) is
    // what reaches it, not the container port -- unlike PostgresConnectionString above, which is
    // read by code running *inside* the API containers, over the shared network. Must target the
    // SAME database names PostgresConnectionString hands the API containers (TestDatabaseConfig's
    // "_test"-suffixed set) -- these two connection-string builders are the only two paths into
    // this Postgres instance, and if they ever named different databases, migrations/seed data
    // would land somewhere the API containers never look at (see TestDatabaseConfig's comment).
    private string HostConnectionString(string database) =>
        $"Host={_postgres.Hostname};Port={_postgres.GetMappedPublicPort(TestDatabaseConfig.ContainerPort)};Database={database};Username={TestDatabaseConfig.Username};Password={TestDatabaseConfig.Password}";

    private static async Task RunDotnetEfDatabaseUpdateAsync(string repoRoot, string projectName, string connectionString)
    {
        // A genuinely fresh checkout (e.g. CI) has no obj/project.assets.json yet, and
        // `dotnet ef database update` does not restore implicitly -- it fails with a confusing
        // "not an SDK-style project" NETSDK1004 error instead. Restore explicitly first.
        await RunDotnetAsync(repoRoot, "restore", $"src/{projectName}");
        await RunDotnetAsync(repoRoot, "ef", "database", "update", "--project", $"src/{projectName}", "--connection", connectionString);
    }

    private static async Task RunDotnetAsync(string workingDirectory, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start dotnet.");
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"'dotnet {string.Join(' ', arguments)}' failed (exit {process.ExitCode}).\n" +
                $"stdout: {await stdoutTask}\nstderr: {await stderrTask}");
        }
    }

    private async Task SeedDatabaseAsync(string repoRoot)
    {
        var adminSql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "tests", "E2ESeedData", "seed-backoffice-admin.sql"));
        var partnerSql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "tests", "E2ESeedData", "seed-e2e-partner.sql"));

        await using var backOfficeConnection = new NpgsqlConnection(HostConnectionString(TestDatabaseConfig.BackOfficeIdentityDatabase));
        await backOfficeConnection.OpenAsync();

        await using (var command = new NpgsqlCommand(adminSql, backOfficeConnection))
        {
            await command.ExecuteNonQueryAsync();
        }

        await using (var command = new NpgsqlCommand(partnerSql, backOfficeConnection))
        {
            await command.ExecuteNonQueryAsync();
        }

        // TestDatabaseConfig.CmsDatabase (Database.Cms) is a different database from
        // BackOfficeIdentityDatabase above -- needs its own connection, not a reused one (see
        // .claude/skills/e2e-endpoint-test).
        var ndisSupportCategorySql = await File.ReadAllTextAsync(Path.Combine(repoRoot, "tests", "E2ESeedData", "seed-e2e-support-category.sql"));

        await using var cmsConnection = new NpgsqlConnection(HostConnectionString(TestDatabaseConfig.CmsDatabase));
        await cmsConnection.OpenAsync();

        await using (var command = new NpgsqlCommand(ndisSupportCategorySql, cmsConnection))
        {
            await command.ExecuteNonQueryAsync();
        }
    }

    private async Task<string> GetPartnerTokenAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/partner/token")
        {
            Content = JsonContent.Create(new { partnerId = TestConfig.PartnerId, partnerSignature = TestConfig.PartnerSignature }, options: JsonDefaults.Options)
        };
        request.Headers.Add("X-Partner-Public-Key", TestConfig.PartnerPublicKeyOneLine);

        using var response = await IdentityApi.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Partner token request failed ({response.StatusCode}): {body}. Has tests/E2ESeedData/seed-e2e-partner.sql been applied to {TestDatabaseConfig.BackOfficeIdentityDatabase}?");
        }

        var token = await response.Content.ReadFromJsonAsync<PartnerTokenResponse>(JsonDefaults.Options);
        return token?.AccessToken ?? throw new InvalidOperationException("Partner token response had no accessToken.");
    }

    private Task<string> LoginBackOfficeAdminAsync()
        => LoginBackOfficeUserAsync(TestConfig.SeededAdminEmail, TestConfig.SeededAdminPassword);

    // A fresh back-office account with one role, created by the seeded admin and signed in as itself
    // -- for facts about what an account can do with its OWN things (its budget), or what a non-admin
    // role is refused.
    public async Task<(Guid Id, string Token)> CreateAndLoginBackOfficeUserAsync(string role, string fullName = "E2E Back-office User")
    {
        var email = $"e2e-bo-{Guid.NewGuid():N}@example.com";
        const string password = "E2ePassw0rd!";
        var id = await SendAdminForIdAsync(HttpMethod.Post, "/api/users/v1", new
        {
            email,
            userName = email,
            fullName,
            password,
            roles = new[] { role }
        });
        return (id, await LoginBackOfficeUserAsync(email, password));
    }

    private async Task<string> LoginBackOfficeUserAsync(string email, string password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/backoffice/auth/login")
        {
            Content = JsonContent.Create(new { email, password }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PartnerAccessToken);
        request.Headers.Add("X-Scope", "backoffice.auth.login");

        using var response = await IdentityApi.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"BackOffice login for {email} failed ({response.StatusCode}): {body}. For the seeded admin: has tests/E2ESeedData/seed-backoffice-admin.sql been applied?");
        }

        var token = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        return token?.AccessToken ?? throw new InvalidOperationException("BackOffice login response had no accessToken.");
    }

    // Drives the full registration email-verification flow for real (send-otp -> capture the OTP
    // via Mailpit -> verify-otp -> register) -- see PublicSiteAuthController and
    // ConsumerRegistrationVerificationService. Every test in this suite needing "a freshly
    // self-registered consumer" goes through this now that Register hard-requires a verified
    // email; there is no way to create one over HTTP without it any more.
    public async Task<Guid> RegisterConsumerViaEmailVerificationAsync(
        string email,
        string password = "E2ePassw0rd!",
        string fullName = "E2E Test Consumer",
        string role = "NDISParticipant",
        bool allowAdminContact = true,
        bool acceptPrivacyPolicy = true)
    {
        await SendRegistrationOtpAsync(email);
        var otp = await WaitForOtpEmailAsync(email);
        var verificationToken = await VerifyRegistrationOtpAsync(email, otp);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/register")
        {
            Content = JsonContent.Create(new { email, password, fullName, role, allowAdminContact, acceptPrivacyPolicy, verificationToken }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PartnerAccessToken);
        request.Headers.Add("X-Scope", "publicsite.auth.register");

        using var response = await IdentityApi.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Consumer registration failed ({response.StatusCode}): {body}");
        }

        var registered = await response.Content.ReadFromJsonAsync<IdDto>(JsonDefaults.Options)
            ?? throw new InvalidOperationException("Consumer registration response had no data.");
        return registered.Id;
    }

    private async Task SendRegistrationOtpAsync(string email)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/register/send-otp")
        {
            Content = JsonContent.Create(new { email }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PartnerAccessToken);
        request.Headers.Add("X-Scope", "publicsite.auth.register");

        using var response = await IdentityApi.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Registration OTP request failed ({response.StatusCode}): {body}");
        }
    }

    private async Task<string> VerifyRegistrationOtpAsync(string email, string otp)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/register/verify-otp")
        {
            Content = JsonContent.Create(new { email, otp }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PartnerAccessToken);
        request.Headers.Add("X-Scope", "publicsite.auth.register");

        using var response = await IdentityApi.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Registration OTP verification failed ({response.StatusCode}): {body}");
        }

        var result = await response.Content.ReadFromJsonAsync<VerifyRegistrationOtpResultDto>(JsonDefaults.Options);
        return result?.VerificationToken ?? throw new InvalidOperationException("Verify-otp response had no VerificationToken.");
    }

    // Polls Mailpit's own HTTP API for the most recently delivered email to `toEmail` and extracts
    // its 6-digit OTP -- delivery to Mailpit is asynchronous relative to the SMTP send completing
    // (identity-api's own fire-and-forget SendAsync call returning), hence the short poll/retry
    // loop. The regex matches OtpCode.html's rendered `class="otp-code">123456</div>` markup --
    // same pattern ConsumerPasswordResetServiceTests.ExtractOtp uses against a captured email body.
    public async Task<string> WaitForOtpEmailAsync(string toEmail, CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var html = await TryGetLatestEmailHtmlAsync(toEmail, cancellationToken);
            if (html is not null)
            {
                var match = Regex.Match(html, "class=\"otp-code\">(\\d{6})<");
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }

            await Task.Delay(250, cancellationToken);
        }

        throw new InvalidOperationException($"No OTP email arrived for {toEmail} within the timeout.");
    }

    private async Task<string?> TryGetLatestEmailHtmlAsync(string toEmail, CancellationToken cancellationToken)
    {
        using var listResponse = await Mailpit.GetAsync("/api/v1/messages?limit=50", cancellationToken);
        if (!listResponse.IsSuccessStatusCode)
        {
            return null;
        }

        var list = await listResponse.Content.ReadFromJsonAsync<MailpitMessagesResult>(JsonDefaults.Options, cancellationToken);
        var latest = list?.Messages
            .Where(m => m.To.Any(t => string.Equals(t.Address, toEmail, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(m => m.Created)
            .FirstOrDefault();
        if (latest is null)
        {
            return null;
        }

        using var messageResponse = await Mailpit.GetAsync($"/api/v1/message/{latest.ID}", cancellationToken);
        if (!messageResponse.IsSuccessStatusCode)
        {
            return null;
        }

        var message = await messageResponse.Content.ReadFromJsonAsync<MailpitMessage>(JsonDefaults.Options, cancellationToken);
        return message?.HTML;
    }

    private sealed class MailpitMessagesResult
    {
        public List<MailpitMessageSummary> Messages { get; set; } = [];
    }

    private sealed class MailpitMessageSummary
    {
        public string ID { get; set; } = string.Empty;
        public List<MailpitAddress> To { get; set; } = [];
        public DateTime Created { get; set; }
    }

    private sealed class MailpitAddress
    {
        public string Address { get; set; } = string.Empty;
    }

    private sealed class MailpitMessage
    {
        public string HTML { get; set; } = string.Empty;
    }

    // A freshly self-registered, logged-in consumer, optionally funded. Use it rather than
    // ConsumerAccessToken whenever a test changes or asserts on the consumer's own state (credits,
    // profile), since the fixture consumer is shared by the whole "E2E" collection.
    public async Task<(Guid Id, string Email, string Token)> RegisterAndLoginConsumerAsync(
        decimal credits = 0m, string fullName = "E2E Test Consumer", string role = "NDISParticipant")
    {
        var email = $"e2e-{Guid.NewGuid():N}@example.com";
        var id = await RegisterConsumerViaEmailVerificationAsync(email, fullName: fullName, role: role);
        var token = await LoginConsumerAsync(email);
        if (credits > 0)
        {
            await FundConsumerAsync(id, credits);
        }
        return (id, email, token);
    }

    // Credits a consumer through the real money path -- an admin CREDIT SALE of `credits` points of
    // the Credit product's default variant, paid from the seeded bootstrap admin's AUD budget at the
    // variant's price (1.00 AUD a point), created then completed. One point = one credit, so `credits`
    // must be a whole number.
    public async Task FundConsumerAsync(Guid consumerId, decimal credits)
    {
        var transactionId = await SendAdminForIdAsync(HttpMethod.Post, "/api/transactions/v1/deposit",
            new { toPartyType = "Consumer", toPartyId = consumerId, currencyCode = "AUD", points = credits });
        await SendAdminForIdAsync(HttpMethod.Put, $"/api/transactions/v1/{transactionId}/status", new { status = "Completed" });
    }

    // The seeded WELCOME campaign (SeedWelcomeCampaign), kept Paused by the fixture. The seeded admin
    // is its funder, so AdminAccessToken may resume it; a fact that does pauses it again in a finally.
    public Guid WelcomeCampaignId { get; private set; }

    public Task PauseWelcomeCampaignAsync() => SendAdminForIdAsync(HttpMethod.Post, $"/api/campaigns/v1/{WelcomeCampaignId}/pause", new { });

    public Task ResumeWelcomeCampaignAsync() => SendAdminForIdAsync(HttpMethod.Post, $"/api/campaigns/v1/{WelcomeCampaignId}/resume", new { });

    private async Task<Guid> FindWelcomeCampaignIdAsync()
    {
        using var request = HttpRequestExtensions.NewAuthorizedRequest(HttpMethod.Get, "/api/campaigns/v1?searchTerm=WELCOME", AdminAccessToken);
        using var response = await BackOfficeApi.SendAsync(request);
        var page = await response.Content.ReadFromJsonAsync<PaginatedApiResponse<CampaignCodeDto>>(JsonDefaults.Options);
        return page?.Data?.Items.SingleOrDefault(c => c.Code == "WELCOME")?.Id
            ?? throw new InvalidOperationException("The seeded WELCOME campaign wasn't found -- did SeedWelcomeCampaign run?");
    }

    private sealed class CampaignCodeDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
    }

    private async Task<Guid> SendAdminForIdAsync(HttpMethod method, string path, object body)
    {
        using var request = HttpRequestExtensions.NewAuthorizedRequest(method, path, AdminAccessToken);
        request.Content = JsonContent.Create(body, options: JsonDefaults.Options);
        using var response = await BackOfficeApi.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{method} {path} failed ({response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
        }

        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<IdDto>>(JsonDefaults.Options);
        return envelope?.Data?.Id ?? throw new InvalidOperationException($"{method} {path} returned no id.");
    }

    private async Task<string> LoginConsumerAsync(string email)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/publicsite/auth/login")
        {
            Content = JsonContent.Create(new { email, password = "E2ePassw0rd!" }, options: JsonDefaults.Options)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", PartnerAccessToken);
        request.Headers.Add("X-Scope", "publicsite.auth.login");

        using var response = await IdentityApi.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Consumer login failed ({response.StatusCode}): {body}");
        }

        var token = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(JsonDefaults.Options);
        return token?.AccessToken ?? throw new InvalidOperationException("Consumer login response had no accessToken.");
    }
}

[CollectionDefinition("E2E")]
public sealed class E2ECollection : ICollectionFixture<E2EFixture>;
