using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignStatusHistory;

public class CampaignStatusHistoryExecution : BaseDataExecution<CmsDbContext, CampaignStatusHistoryEntity>,
ICampaignStatusHistoryExecution
{
    public CampaignStatusHistoryExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
