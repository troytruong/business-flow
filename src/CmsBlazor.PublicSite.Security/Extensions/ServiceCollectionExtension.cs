using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.PublicSite.Security.Interfaces;
using CmsBlazor.PublicSite.Security.Options;
using CmsBlazor.PublicSite.Security.Services;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.PublicSite.Security.Extensions;
public static class ServiceCollectionExtension
{
    public static void AddPublicSiteSecurityServices(this IServiceCollection services, JwtOptions jwtOptions)
    {
        services.AddSingleton(jwtOptions);
        services.AddIdentityCore<ConsumerIdentityEntity>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequiredLength = 8;
        })
        .AddRoles<ConsumerRoleEntity>()
        .AddEntityFrameworkStores<ConsumerIdentityDbContext>()
        .AddDefaultTokenProviders();

        services.AddScoped<IIdentityContext<ConsumerIdentityEntity>, ConsumerIdentityContext>();
        services.AddScoped<ITokenService<ConsumerIdentityEntity>, TokenService>();
    }

    // Separate from AddPublicSiteSecurityServices so the forgot-password feature's wiring (and
    // its SMTP/base-URL dependency) is explicit at the Program.cs call site rather than bundled
    // into the base auth setup every consumer of that method would otherwise pull in.
    public static void AddConsumerPasswordReset(this IServiceCollection services, PasswordResetOptions options)
    {
        services.AddSingleton(options);
        services.AddScoped<IConsumerPasswordResetService, ConsumerPasswordResetService>();

        // The "Default" token provider (from AddDefaultTokenProviders) backs
        // GeneratePasswordResetTokenAsync/ResetPasswordAsync -- nothing else in PublicSite uses a
        // token-provider-based flow, so it's safe to set its lifespan globally to the reset
        // link's required 15-minute expiry.
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));
    }

    // Separate from AddPublicSiteSecurityServices for the same reason as AddConsumerPasswordReset
    // -- its SMTP dependency is explicit at the Program.cs call site. No options of its own (unlike
    // password reset, it never emails a link, so there's no base URL to configure).
    public static void AddConsumerRegistrationVerification(this IServiceCollection services)
    {
        services.AddScoped<IConsumerRegistrationVerificationService, ConsumerRegistrationVerificationService>();
    }
}