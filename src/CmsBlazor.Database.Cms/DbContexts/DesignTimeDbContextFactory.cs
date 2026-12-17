using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CmsBlazor.Database.Cms.DbContexts;

public class CmsDbContextFactory : IDesignTimeDbContextFactory<CmsDbContext>
{
    public CmsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CmsDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=cms_blazor;Username=postgres;Password=123456",
        options => options.MigrationsHistoryTable("__EFMigrationsHistory", "cms"));

        return new CmsDbContext(optionsBuilder.Options);
    }
}
