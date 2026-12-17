using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerPrivacyPolicyConsentHistory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IConsumerPrivacyPolicyConsentHistoryRepository<TUserIdentity> :
    IBaseRepository<ConsumerPrivacyPolicyConsentHistoryEntity, IConsumerPrivacyPolicyConsentHistoryExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
