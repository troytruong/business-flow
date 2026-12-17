using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignTriggerCursor;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignTriggerCursorRepository<TUserIdentity> : IBaseRepository<CampaignTriggerCursorEntity, ICampaignTriggerCursorExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
