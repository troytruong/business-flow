using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CampaignStatusHistory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignStatusHistoryRepository<TUserIdentity> : IBaseRepository<CampaignStatusHistoryEntity, ICampaignStatusHistoryExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
