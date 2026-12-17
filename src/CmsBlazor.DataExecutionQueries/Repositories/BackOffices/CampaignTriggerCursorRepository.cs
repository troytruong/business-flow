using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignTriggerCursor;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class CampaignTriggerCursorRepository :
BaseRepository<CampaignTriggerCursorEntity, CampaignTriggerCursorExecution, BackOfficeIdentityEntity>,
ICampaignTriggerCursorRepository<BackOfficeIdentityEntity>
{
    public CampaignTriggerCursorRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
