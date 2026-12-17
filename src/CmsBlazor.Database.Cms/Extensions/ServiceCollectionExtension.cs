using CmsBlazor.Database.Cms.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CmsBlazor.Database.Cms.Extensions;
public static class ServiceCollectionExtension
{
    public static void AddCmsDbContext(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringKey)
    {
        services.AddDbContext<CmsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(connectionStringKey)));
    }
}
