using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerAdminContactConsentHistory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IConsumerAdminContactConsentHistoryRepository<TUserIdentity> :
    IBaseRepository<ConsumerAdminContactConsentHistoryEntity, IConsumerAdminContactConsentHistoryExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
