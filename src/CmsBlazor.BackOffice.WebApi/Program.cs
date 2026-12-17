using CmsBlazor.Core.Extensions;
using CmsBlazor.Core.Behaviors;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.BackgroundJobs;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.BackOffice.WebApi.Extensions;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.OpenApi.Models;
using CmsBlazor.Database.Cms.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Extensions;
using CmsBlazor.Database.ConsumerIdentity.Extensions;
using CmsBlazor.DataExecutionQueries.Extensions;
using CmsBlazor.BackOffice.Security.Extensions;
using CmsBlazor.Security.Middlewares;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Extensions;
using Microsoft.AspNetCore.Identity;
using CmsBlazor.BackOffice.Security.Options;
using System.Reflection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using CmsBlazor.Security.Options;
using CmsBlazor.Storage.Extensions;
using CmsBlazor.Storage.Options;
using CmsBlazor.Integration.HangFireProvider.Extensions;
using CmsBlazor.Integration.Smtp;
using CmsBlazor.Integration.Smtp.Extensions;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// DbContexts
builder.Services.AddCmsDbContext(configuration, "PostgresConnection");
builder.Services.AddBackOfficeIdentityDbContext(configuration, "BackOfficeIdentityConnection");
builder.Services.AddConsumerIdentityDbContext(configuration, "ConsumerIdentityConnection");

var backOfficeJwt = configuration.GetSection("Jwt").Get<JwtOptions>()!;
// Identity
builder.Services.AddBackOfficeSecurityServices(backOfficeJwt);

// JWT Authentication
builder.Services.AddJwtAuthentication(backOfficeJwt);

// Partner (machine-to-machine) RS256 token services — needed here for the Partners
// admin controller (create/rotate/status). PrivateKeyPepper MUST match Identity.WebApi's
// exactly, since a partner's private key created/rotated here is later decrypted by
// Identity.WebApi's IssueToken using the same derivation.
var partnerJwt = configuration.GetSection("PartnerJwt").Get<PartnerJwtOptions>()!;
builder.Services.AddPartnerSecurityServices(partnerJwt);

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

var businessCommandsAssembly = Assembly.Load("CmsBlazor.BusinessCommands");
// MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(businessCommandsAssembly);
    cfg.TypeEvaluator = t => t.Namespace?.StartsWith("CmsBlazor.BusinessCommands.BackOffice") ?? false;
    // Each command's data validation (its BaseCommandHandlerDataValidation) runs before its handler.
    cfg.AddOpenBehavior(typeof(CommandDataValidationBehavior<,>));
});

// Data Execution Queries DI
builder.Services.AddPostgresDataExecutionQueries<BackOfficeIdentityEntity>();
builder.Services.AddScoped<IPasswordHasher<ConsumerIdentityEntity>, PasswordHasher<ConsumerIdentityEntity>>();

// SMTP -- ResetConsumerPasswordCommandHandler emails the admin-set temporary password to the
// consumer. Same Smtp:* config shape as Identity.WebApi (see its Program.cs); each host wires up
// its own SMTP registration rather than one host calling another for it, matching how Hangfire is
// independently registered per host too.
var smtpOptions = configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
builder.Services.AddSmtpEmailSender(smtpOptions);

// Hangfire — jobs live in cms_blazor (Database.Cms), alongside the content they operate on
// (e.g. Pages' scheduled publish), not the identity databases.
builder.Services.AddHangfire(config =>
    config.UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(configuration.GetConnectionString("PostgresConnection")!)));
builder.Services.AddHangfireServer();
builder.Services.AddHangFireProvider();

// Registered explicitly so Hangfire's activator can resolve it (and its constructor
// dependencies) via DI when NDISSupportCatalogueImportProcessor.ProcessAsync is enqueued.
builder.Services.AddScoped<NDISSupportCatalogueImportProcessor>();

// Campaigns: the engine (used by "Process now" and the recurring job) with its triggers, and the job.
builder.Services.AddCampaignEngine();
builder.Services.AddScoped<CampaignProcessor>();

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
app.UseHangfireDashboard();
app.UseCampaignProcessorSchedule();

app.MapControllers();

app.Run();
