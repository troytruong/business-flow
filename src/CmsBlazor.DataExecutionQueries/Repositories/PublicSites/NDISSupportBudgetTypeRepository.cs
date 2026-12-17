using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetType;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class NDISSupportBudgetTypeRepository :
BaseRepository<NDISSupportBudgetTypeEntity, NDISSupportBudgetTypeExecution, ConsumerIdentityEntity>,
INDISSupportBudgetTypeRepository<ConsumerIdentityEntity>
{
    public NDISSupportBudgetTypeRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
