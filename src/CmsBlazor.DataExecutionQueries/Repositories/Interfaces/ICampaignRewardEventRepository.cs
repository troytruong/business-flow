using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignRewardEvent;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignRewardEventRepository<TUserIdentity> : IBaseRepository<CampaignRewardEventEntity, ICampaignRewardEventExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
