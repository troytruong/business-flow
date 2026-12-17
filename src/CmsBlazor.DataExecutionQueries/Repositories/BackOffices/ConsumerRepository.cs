using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Consumer;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class ConsumerRepository :
BaseRepository<ConsumerIdentityEntity, ConsumerExecution, BackOfficeIdentityEntity>,
IConsumerRepository<BackOfficeIdentityEntity>
{
    private readonly ConsumerIdentityDbContext _consumerIdentityDbContext;

    public ConsumerRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        ConsumerIdentityDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
        _consumerIdentityDbContext = dbContext;
    }

    public Task<string> GenerateNextConsumerClientIdAsync(CancellationToken cancellationToken = default) =>
        _consumerIdentityDbContext.GenerateNextConsumerClientIdAsync(cancellationToken);
}