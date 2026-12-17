using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRewardEvent;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class CampaignRewardEventRepository :
BaseRepository<CampaignRewardEventEntity, CampaignRewardEventExecution, ConsumerIdentityEntity>,
ICampaignRewardEventRepository<ConsumerIdentityEntity>
{
    public CampaignRewardEventRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
