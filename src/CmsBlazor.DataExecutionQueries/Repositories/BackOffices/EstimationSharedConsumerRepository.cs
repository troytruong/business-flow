using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSharedConsumer;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class EstimationSharedConsumerRepository :
BaseRepository<EstimationSharedConsumerEntity, EstimationSharedConsumerExecution, BackOfficeIdentityEntity>,
IEstimationSharedConsumerRepository<BackOfficeIdentityEntity>
{
    public EstimationSharedConsumerRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
