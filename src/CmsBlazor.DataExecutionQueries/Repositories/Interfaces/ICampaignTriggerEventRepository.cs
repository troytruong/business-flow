using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignTriggerEvent;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignTriggerEventRepository<TUserIdentity> : IBaseRepository<CampaignTriggerEventEntity, ICampaignTriggerEventExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
