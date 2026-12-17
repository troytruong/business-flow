using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerAdminContactConsentHistory;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class ConsumerAdminContactConsentHistoryRepository :
BaseRepository<ConsumerAdminContactConsentHistoryEntity, ConsumerAdminContactConsentHistoryExecution, BackOfficeIdentityEntity>,
IConsumerAdminContactConsentHistoryRepository<BackOfficeIdentityEntity>
{
    public ConsumerAdminContactConsentHistoryRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        ConsumerIdentityDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
