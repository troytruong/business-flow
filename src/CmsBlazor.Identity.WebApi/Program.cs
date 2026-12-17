using CmsBlazor.BackOffice.Security.Extensions;
using BackOfficeOptions = CmsBlazor.BackOffice.Security.Options;
using PublicSiteOptions = CmsBlazor.PublicSite.Security.Options;
using CmsBlazor.Database.BackOfficeIdentity.Extensions;
using CmsBlazor.Database.ConsumerIdentity.Extensions;
using CmsBlazor.PublicSite.Security.Extensions;
using CmsBlazor.Security.Extensions;
using CmsBlazor.Security.Options;
using CmsBlazor.Integration.Smtp;
using CmsBlazor.Integration.Smtp.Extensions;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// DbContexts
builder.Services.AddBackOfficeIdentityDbContext(configuration, "BackOfficeIdentityConnection");
builder.Services.AddConsumerIdentityDbContext(configuration, "ConsumerIdentityConnection");

// JWT Options
var backOfficeJwt = configuration.GetSection("Jwt:BackOffice").Get<BackOfficeOptions.JwtOptions>()!;
var publicSiteJwt = configuration.GetSection("Jwt:PublicSite").Get<PublicSiteOptions.JwtOptions>()!;

// Identity - BackOffice
builder.Services.AddBackOfficeSecurityServices(backOfficeJwt);

// Identity - Consumer
builder.Services.AddPublicSiteSecurityServices(publicSiteJwt);

// JWT Authentication (accepts tokens from both issuers)
builder.Services.AddJwtAuthentication(backOfficeJwt, publicSiteJwt);

// Partner (machine-to-machine) RS256 token services
var partnerJwt = configuration.GetSection("PartnerJwt").Get<PartnerJwtOptions>()!;
builder.Services.AddPartnerSecurityServices(partnerJwt);

// Forgot-password: SMTP delivery for the OTP/reset-link emails, plus the service that
// orchestrates the OTP + Identity reset-token flow (see ConsumerPasswordResetService).
var smtpOptions = configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
builder.Services.AddSmtpEmailSender(smtpOptions);

var passwordResetOptions = configuration.GetSection("PasswordReset").Get<PublicSiteOptions.PasswordResetOptions>() ?? new PublicSiteOptions.PasswordResetOptions();
builder.Services.AddConsumerPasswordReset(passwordResetOptions);

// Registration email verification: same SMTP delivery as above, gates PublicSiteAuthController.Register
// behind a verified OTP (see ConsumerRegistrationVerificationService).
builder.Services.AddConsumerRegistrationVerification();

// Controllers & Swagger
// Responses leave out null properties -- a client reads a missing one as null.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "CmsBlazor Identity API", Version = "v1" });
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

// Rate limiting (protects auth endpoints from brute-force / credential-stuffing)
var authPermitLimit = configuration.GetValue<int?>("RateLimiting:Auth:PermitLimit") ?? 10;
var authWindowSeconds = configuration.GetValue<int?>("RateLimiting:Auth:WindowSeconds") ?? 60;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
    {
        // Bucket per access token (jti) once authenticated; fall back to client IP
        // for anonymous requests (register/login carry no access token).
        var jti = httpContext.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        var partitionKey = !string.IsNullOrEmpty(jti)
            ? $"token:{jti}"
            : $"ip:{httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromSeconds(authWindowSeconds),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "CmsBlazor Identity API v1"));
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

app.Run();
