using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetTypeCategory;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class NDISSupportBudgetTypeCategoryRepository :
BaseRepository<NDISSupportBudgetTypeCategoryEntity, NDISSupportBudgetTypeCategoryExecution, ConsumerIdentityEntity>,
INDISSupportBudgetTypeCategoryRepository<ConsumerIdentityEntity>
{
    public NDISSupportBudgetTypeCategoryRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
