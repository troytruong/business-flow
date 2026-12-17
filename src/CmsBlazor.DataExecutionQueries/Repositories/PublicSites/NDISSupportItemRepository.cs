using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportItem;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class NDISSupportItemRepository :
BaseRepository<NDISSupportItemEntity, NDISSupportItemExecution, ConsumerIdentityEntity>,
INDISSupportItemRepository<ConsumerIdentityEntity>
{
    public NDISSupportItemRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
