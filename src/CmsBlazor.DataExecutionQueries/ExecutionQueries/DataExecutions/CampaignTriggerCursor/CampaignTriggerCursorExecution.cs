using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignTriggerCursor;

public class CampaignTriggerCursorExecution : BaseDataExecution<CmsDbContext, CampaignTriggerCursorEntity>,
ICampaignTriggerCursorExecution
{
    public CampaignTriggerCursorExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
