using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Page;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class PageRepository : 
BaseRepository<PageEntity, PageExecution, ConsumerIdentityEntity>, 
IPageRepository<ConsumerIdentityEntity>
{
    public PageRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}