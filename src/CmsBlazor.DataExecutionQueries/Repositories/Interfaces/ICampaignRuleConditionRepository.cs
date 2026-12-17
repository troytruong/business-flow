using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRuleCondition;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignRuleConditionRepository<TUserIdentity> : IBaseRepository<CampaignRuleConditionEntity, ICampaignRuleConditionExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
