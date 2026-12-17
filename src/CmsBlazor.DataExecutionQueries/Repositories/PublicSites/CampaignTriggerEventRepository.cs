using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignTriggerEvent;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class CampaignTriggerEventRepository :
BaseRepository<CampaignTriggerEventEntity, CampaignTriggerEventExecution, ConsumerIdentityEntity>,
ICampaignTriggerEventRepository<ConsumerIdentityEntity>
{
    public CampaignTriggerEventRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
