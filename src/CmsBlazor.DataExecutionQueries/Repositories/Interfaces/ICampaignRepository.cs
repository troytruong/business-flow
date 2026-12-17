using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Campaign;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface ICampaignRepository<TUserIdentity> : IBaseRepository<CampaignEntity, ICampaignExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
    Task<bool> TryChangeStatusAsync(
        Guid campaignId,
        CampaignStatus from,
        CampaignStatus? orFrom,
        CampaignStatus to,
        DateTime changedAt,
        CancellationToken cancellationToken);
}
