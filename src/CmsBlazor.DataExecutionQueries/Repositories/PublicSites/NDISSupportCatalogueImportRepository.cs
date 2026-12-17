using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportCatalogueImport;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class NDISSupportCatalogueImportRepository :
BaseRepository<NDISSupportCatalogueImportEntity, NDISSupportCatalogueImportExecution, ConsumerIdentityEntity>,
INDISSupportCatalogueImportRepository<ConsumerIdentityEntity>
{
    public NDISSupportCatalogueImportRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
