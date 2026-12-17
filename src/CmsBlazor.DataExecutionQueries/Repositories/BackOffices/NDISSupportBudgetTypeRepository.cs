using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetType;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class NDISSupportBudgetTypeRepository :
BaseRepository<NDISSupportBudgetTypeEntity, NDISSupportBudgetTypeExecution, BackOfficeIdentityEntity>,
INDISSupportBudgetTypeRepository<BackOfficeIdentityEntity>
{
    public NDISSupportBudgetTypeRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
