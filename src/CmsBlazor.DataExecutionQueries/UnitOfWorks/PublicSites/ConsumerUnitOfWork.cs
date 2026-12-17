using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Exceptions;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.PublicSites;
public sealed class ConsumerUnitOfWork: BaseUnitOfWork<ConsumerIdentityDbContext, ConsumerIdentityEntity>,
    IConsumerUnitOfWork<ConsumerIdentityEntity>
{
    public IConsumerRepository<ConsumerIdentityEntity> ConsumerRepository { get; }
    public IConsumerRoleRepository<ConsumerIdentityEntity> ConsumerRoleRepository { get; }

    public ConsumerUnitOfWork(
        IServiceProvider serviceProvider,
        ConsumerIdentityDbContext dbContext,
        IIdentityContext<ConsumerIdentityEntity> userIdentityContext): base(dbContext, userIdentityContext)
    {
        #region Repositories
        ConsumerRepository = serviceProvider.GetRequiredService<IConsumerRepository<ConsumerIdentityEntity>>();
        ConsumerRoleRepository = serviceProvider.GetRequiredService<IConsumerRoleRepository<ConsumerIdentityEntity>>();
        #endregion
    }

    public async Task ExecuteInTransactionAsync(Func<IConsumerUnitOfWork<ConsumerIdentityEntity>, CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<Task>(async (uow, ct) =>
        {
            await action(uow, ct);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<IConsumerUnitOfWork<ConsumerIdentityEntity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (!typeof(IConsumerUnitOfWork<ConsumerIdentityEntity>).IsInterface)
        {
            throw new InvalidOperationException($"The unit of work type must be an interface");
        }

        if (!typeof(IConsumerUnitOfWork<ConsumerIdentityEntity>).IsAssignableFrom(this.GetType()))
        {
            throw new InvalidOperationException($"The unit of work type must implement IConsumerUnitOfWork<ConsumerIdentity>");
        }

        try
        {
            return await base.ExecuteInTransactionAsync<ConsumerUnitOfWork, T>(action, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new RepositoryException("An error occurred while executing the transaction.", ex);
        }
    }
}
