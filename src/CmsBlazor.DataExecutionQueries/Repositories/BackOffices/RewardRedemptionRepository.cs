using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.RewardRedemption;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class RewardRedemptionRepository :
BaseRepository<RewardRedemptionEntity, RewardRedemptionExecution, BackOfficeIdentityEntity>,
IRewardRedemptionRepository<BackOfficeIdentityEntity>
{
    public RewardRedemptionRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
