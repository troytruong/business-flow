using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSupportItemPrice;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class EstimationSupportItemPriceRepository :
BaseRepository<EstimationSupportItemPriceEntity, EstimationSupportItemPriceExecution, BackOfficeIdentityEntity>,
IEstimationSupportItemPriceRepository<BackOfficeIdentityEntity>
{
    public EstimationSupportItemPriceRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
