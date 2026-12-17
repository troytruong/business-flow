using CmsBlazor.Core.Extensions;
using CmsBlazor.Core.Behaviors;
using Microsoft.OpenApi.Models;
using CmsBlazor.Database.Cms.Extensions;
using CmsBlazor.Database.ConsumerIdentity.Extensions;
using CmsBlazor.DataExecutionQueries.Extensions;
using CmsBlazor.PublicSite.Security.Extensions;
using CmsBlazor.Security.Middlewares;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Extensions;
using CmsBlazor.PublicSite.Security.Options;
using System.Reflection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using CmsBlazor.Storage.Extensions;
using CmsBlazor.Storage.Options;
using CmsBlazor.Integration.PuppeteerPdf;
using CmsBlazor.Integration.PuppeteerPdf.Extensions;
using CmsBlazor.Integration.SignalR.Extensions;
using CmsBlazor.Integration.Smtp;
using CmsBlazor.Integration.Smtp.Extensions;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.BackgroundJobs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Options;
using Hangfire;
using Hangfire.PostgreSql;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// DbContexts
builder.Services.AddCmsDbContext(configuration, "PostgresConnection");
builder.Services.AddConsumerIdentityDbContext(configuration, "ConsumerIdentityConnection");

var publicSiteJwt = configuration.GetSection("Jwt").Get<JwtOptions>()!;
// Identity
builder.Services.AddPublicSiteSecurityServices(publicSiteJwt);

// JWT Authentication
builder.Services.AddJwtAuthentication(publicSiteJwt);

// EstimationExportHub's connection is a plain WebSocket handshake, not a browser XHR -- there's
// no Authorization header to attach, so the .NET SignalR client (PublicSite.WebUI's
// EstimationExportRealtimeClient) sends the access token as an "access_token" query string value
// instead (the documented ASP.NET Core SignalR + JWT pattern). Scoped to the hub's own path only,
// so every other JWT-protected endpoint on this host still requires a real Authorization header.
builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
{
    var previousOnMessageReceived = options.Events?.OnMessageReceived;
    options.Events ??= new JwtBearerEvents();
    options.Events.OnMessageReceived = async context =>
    {
        var accessToken = context.Request.Query["access_token"];
        if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/estimation-export"))
        {
            context.Token = accessToken;
        }

        if (previousOnMessageReceived is not null)
        {
            await previousOnMessageReceived(context);
        }
    };
});

// Real-time push for EstimationExportProcessor -- see IEstimationExportNotifier.
builder.Services.AddEstimationExportRealtime();

// Blob storage -- backs the estimation-export PDF artifact (EstimationExportEntity.BlobName).
var fileStorageSection = configuration.GetSection("FileStorage");
var storageProvider = fileStorageSection.GetValue<string>("StorageProvider");
if (storageProvider == "AzureBlob")
{
    var azureBlobOptions = fileStorageSection.Get<AzureBlobStorageOptions>()!;
    builder.Services.AddAzureBlobFileStorage(azureBlobOptions);
}
else if (storageProvider == "FileSystem")
{
    var fileSystemOptions = fileStorageSection.Get<FileSystemStorageOptions>()!;
    builder.Services.AddLocalFileSystemStorage(fileSystemOptions);
}

// Headless-Chromium HTML->PDF rendering for EstimationExportProcessor.
var puppeteerOptions = configuration.GetSection("PuppeteerPdf").Get<PuppeteerPdfOptions>() ?? new PuppeteerPdfOptions();
builder.Services.AddPuppeteerPdfRendering(puppeteerOptions);

// Hangfire -- jobs live in cms_blazor (Database.Cms), the same Postgres job storage
// BackOffice.WebApi's server uses. Pinned to its own "estimation-export"/"estimation-invite"
// queues rather than the unconfigured "default" queue BackOffice.WebApi's server listens on:
// without that split, either server could dequeue the other's job type and fail to resolve its
// constructor dependencies from DI (EstimationExportProcessor/EstimationSharingInviteProcessor
// need ICmsUnitOfWork<ConsumerIdentityEntity>, which BackOffice.WebApi never registers, and vice
// versa for NDISSupportCatalogueImportProcessor here).
builder.Services.AddHangfire(config =>
    config.UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(configuration.GetConnectionString("PostgresConnection")!)));
builder.Services.AddHangfireServer(options =>
{
    options.Queues = ["estimation-export", "estimation-invite"];
});

// Registered explicitly so Hangfire's activator can resolve it (and its constructor
// dependencies) via DI when EstimationExportProcessor.ProcessAsync is enqueued.
builder.Services.AddScoped<EstimationExportProcessor>();

// Same reason as above -- EstimationSharingInviteProcessor.ProcessAsync is enqueued by
// InviteSharedConsumerCommandHandler.
builder.Services.AddScoped<EstimationSharingInviteProcessor>();

var businessCommandsAssembly = Assembly.Load("CmsBlazor.BusinessCommands");
// MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(businessCommandsAssembly);
    cfg.TypeEvaluator = t => t.Namespace?.StartsWith("CmsBlazor.BusinessCommands.PublicSite") ?? false;
    // Each command's data validation (its BaseCommandHandlerDataValidation) runs before its handler.
    cfg.AddOpenBehavior(typeof(CommandDataValidationBehavior<,>));
});

// Data Execution Queries DI
builder.Services.AddPostgresDataExecutionQueries<ConsumerIdentityEntity>();

// SMTP -- EstimationSharingInviteProcessor emails invited-but-unregistered consumers. Same
// Smtp:* config shape as the other two hosts (see BackOffice.WebApi/Identity.WebApi's Program.cs);
// each host wires up its own SMTP registration rather than one host calling another for it.
var smtpOptions = configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
builder.Services.AddSmtpEmailSender(smtpOptions);

// Where EstimationSharingInviteProcessor points an invited-but-unregistered email's
// "create an account" (and decline) links.
var estimationSharingOptions = configuration.GetSection("EstimationSharing").Get<EstimationSharingOptions>() ?? new EstimationSharingOptions();
builder.Services.AddSingleton(estimationSharingOptions);

// Controllers & Swagger
// Responses leave out null properties -- a client reads a missing one as null.
builder.Services.AddControllers(options =>
{
    options.Filters.Add<CmsExceptionFilterAttribute>();
})
    .AddJsonOptions(options => options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)
    // Every error -- annotations, validation handlers, handlers, exceptions, 401/403 -- answers as a
    // standard ValidationProblemDetails {type, title, status, errors, traceId}.
    .AddValidationProblemErrors();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "CmsBlazor API", Version = "v1" });
    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = JwtBearerDefaults.AuthenticationScheme }
            },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "CmsBlazor API v1"));
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapEstimationExportHub();

app.Run();
