using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerPrivacyPolicyConsentHistory;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class ConsumerPrivacyPolicyConsentHistoryRepository :
BaseRepository<ConsumerPrivacyPolicyConsentHistoryEntity, ConsumerPrivacyPolicyConsentHistoryExecution, BackOfficeIdentityEntity>,
IConsumerPrivacyPolicyConsentHistoryRepository<BackOfficeIdentityEntity>
{
    public ConsumerPrivacyPolicyConsentHistoryRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        ConsumerIdentityDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
