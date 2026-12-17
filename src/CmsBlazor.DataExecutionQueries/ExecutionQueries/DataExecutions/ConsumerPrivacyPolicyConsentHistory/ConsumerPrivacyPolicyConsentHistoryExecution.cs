using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerPrivacyPolicyConsentHistory;

public class ConsumerPrivacyPolicyConsentHistoryExecution :
    BaseDataExecution<ConsumerIdentityDbContext, ConsumerPrivacyPolicyConsentHistoryEntity>,
    IConsumerPrivacyPolicyConsentHistoryExecution
{
    public ConsumerPrivacyPolicyConsentHistoryExecution(
        IBaseIdentityContext security,
        ConsumerIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
