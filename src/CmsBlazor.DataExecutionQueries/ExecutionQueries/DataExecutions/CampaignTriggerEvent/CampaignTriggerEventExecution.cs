using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignTriggerEvent;

public class CampaignTriggerEventExecution : BaseDataExecution<CmsDbContext, CampaignTriggerEventEntity>,
ICampaignTriggerEventExecution
{
    public CampaignTriggerEventExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
