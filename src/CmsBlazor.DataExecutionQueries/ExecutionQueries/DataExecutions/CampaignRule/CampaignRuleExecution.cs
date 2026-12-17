using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRule;

public class CampaignRuleExecution : BaseDataExecution<CmsDbContext, CampaignRuleEntity>,
ICampaignRuleExecution
{
    public CampaignRuleExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
