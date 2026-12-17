using System.Text;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.Security.Options;
using CmsBlazor.Security.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CmsBlazor.Security.Extensions;

public static class ServiceCollectionExtension
{
    public static void AddJwtAuthentication(this IServiceCollection services, params BaseJwtOptions[] jwtOptionsList)
    {
        // JWT Authentication (accepts tokens from both issuers)
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuers = jwtOptionsList.Select(x => x.Issuer).ToArray(),
                ValidAudiences = jwtOptionsList.Select(x => x.Audience).ToArray(),
                IssuerSigningKeys = jwtOptionsList.Select(x => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(x.SecretKey))).ToArray()
            };
        });

        services.AddAuthorization();
        services.AddHttpContextAccessor();
    }

    // Registers RS256 partner (machine-to-machine) token services.
    public static void AddPartnerSecurityServices(this IServiceCollection services, PartnerJwtOptions partnerJwtOptions)
    {
        services.AddSingleton(partnerJwtOptions);
        services.AddSingleton<IPartnerTokenService, PartnerTokenService>();
    }
}