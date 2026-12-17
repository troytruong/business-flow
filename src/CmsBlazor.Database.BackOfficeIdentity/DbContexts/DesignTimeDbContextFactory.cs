using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CmsBlazor.Database.BackOfficeIdentity.DbContexts;

public class BackOfficeIdentityDbContextFactory : IDesignTimeDbContextFactory<BackOfficeIdentityDbContext>
{
    public BackOfficeIdentityDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BackOfficeIdentityDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=cms_backoffice;Username=postgres;Password=123456;",
            options => options.MigrationsHistoryTable("__EFMigrationsHistory", "backoffice"));

        return new BackOfficeIdentityDbContext(optionsBuilder.Options);
    }
}
