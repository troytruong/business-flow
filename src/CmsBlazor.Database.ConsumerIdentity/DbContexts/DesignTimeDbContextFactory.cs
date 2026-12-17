using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CmsBlazor.Database.ConsumerIdentity.DbContexts;

public class ConsumerIdentityDbContextFactory : IDesignTimeDbContextFactory<ConsumerIdentityDbContext>
{
    public ConsumerIdentityDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ConsumerIdentityDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=cms_consumer;Username=postgres;Password=123456",
            options => options.MigrationsHistoryTable("__EFMigrationsHistory", "consumer"));

        return new ConsumerIdentityDbContext(optionsBuilder.Options);
    }
}
