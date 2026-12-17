using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRule;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignRuleRepository<TUserIdentity> : IBaseRepository<CampaignRuleEntity, ICampaignRuleExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
    Task AddWithChildrenAsync(
        CampaignRuleEntity rule,
        IEnumerable<CampaignRuleConditionEntity> conditions,
        IEnumerable<CampaignRewardEventEntity> rewardEvents);

    Task AddChildrenAsync(
        Guid ruleId,
        IEnumerable<CampaignRuleConditionEntity> conditions,
        IEnumerable<CampaignRewardEventEntity> rewardEvents);
}
