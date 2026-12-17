using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSupportItemPrice;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class EstimationSupportItemPriceRepository :
BaseRepository<EstimationSupportItemPriceEntity, EstimationSupportItemPriceExecution, ConsumerIdentityEntity>,
IEstimationSupportItemPriceRepository<ConsumerIdentityEntity>
{
    public EstimationSupportItemPriceRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
