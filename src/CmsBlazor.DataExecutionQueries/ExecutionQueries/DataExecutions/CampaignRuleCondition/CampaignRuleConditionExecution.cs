using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRuleCondition;

public class CampaignRuleConditionExecution : BaseDataExecution<CmsDbContext, CampaignRuleConditionEntity>,
ICampaignRuleConditionExecution
{
    public CampaignRuleConditionExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
