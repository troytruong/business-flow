using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Database.ConsumerIdentity.Extensions;
public static class ServiceCollectionExtension
{
    public static void AddConsumerIdentityDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringKey)
    {
        services.AddDbContext<ConsumerIdentityDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(connectionStringKey)));
    }
}
