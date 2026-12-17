using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerAdminContactConsentHistory;

public class ConsumerAdminContactConsentHistoryExecution :
    BaseDataExecution<ConsumerIdentityDbContext, ConsumerAdminContactConsentHistoryEntity>,
    IConsumerAdminContactConsentHistoryExecution
{
    public ConsumerAdminContactConsentHistoryExecution(
        IBaseIdentityContext security,
        ConsumerIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
