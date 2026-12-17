using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportItem;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class NDISSupportItemRepository :
BaseRepository<NDISSupportItemEntity, NDISSupportItemExecution, BackOfficeIdentityEntity>,
INDISSupportItemRepository<BackOfficeIdentityEntity>
{
    public NDISSupportItemRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
