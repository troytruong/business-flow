using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRewardEvent;

public class CampaignRewardEventExecution : BaseDataExecution<CmsDbContext, CampaignRewardEventEntity>,
ICampaignRewardEventExecution
{
    public CampaignRewardEventExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
