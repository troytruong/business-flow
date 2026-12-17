using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Database.BackOfficeIdentity.Extensions;
public static class ServiceCollectionExtension
{
    public static void AddBackOfficeIdentityDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringKey)
    {
        services.AddDbContext<BackOfficeIdentityDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(connectionStringKey)));
    }
}
