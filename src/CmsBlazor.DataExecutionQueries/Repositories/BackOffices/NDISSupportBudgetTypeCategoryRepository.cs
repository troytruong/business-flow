using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetTypeCategory;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class NDISSupportBudgetTypeCategoryRepository :
BaseRepository<NDISSupportBudgetTypeCategoryEntity, NDISSupportBudgetTypeCategoryExecution, BackOfficeIdentityEntity>,
INDISSupportBudgetTypeCategoryRepository<BackOfficeIdentityEntity>
{
    public NDISSupportBudgetTypeCategoryRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
