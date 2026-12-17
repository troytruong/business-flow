using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Transaction;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.Cms.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.PublicSites;
public sealed class TransactionRepository :
BaseRepository<TransactionEntity, TransactionExecution, ConsumerIdentityEntity>,
ITransactionRepository<ConsumerIdentityEntity>
{
    public TransactionRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
