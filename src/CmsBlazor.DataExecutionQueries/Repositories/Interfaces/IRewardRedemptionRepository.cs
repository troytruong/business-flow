using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.RewardRedemption;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IRewardRedemptionRepository<TUserIdentity> : IBaseRepository<RewardRedemptionEntity, IRewardRedemptionExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
