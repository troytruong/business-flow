using CmsBlazor.BackOffice.Security.Options;
using CmsBlazor.BackOffice.Security.Services;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.BackOffice.Security.Extensions;
public static class ServiceCollectionExtension
{
    public static void AddBackOfficeSecurityServices(this IServiceCollection services, JwtOptions jwtOptions)
    {
        services.AddSingleton(jwtOptions);
        services.AddIdentityCore<BackOfficeIdentityEntity>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequiredLength = 8;
        })
        .AddRoles<BackOfficeRoleEntity>()
        .AddEntityFrameworkStores<BackOfficeIdentityDbContext>()
        .AddDefaultTokenProviders();

        services.AddScoped<IIdentityContext<BackOfficeIdentityEntity>, BackOfficeIdentityContext>();
        services.AddScoped<ITokenService<BackOfficeIdentityEntity>, TokenService>();
    }
}