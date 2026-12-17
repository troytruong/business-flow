using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Exceptions;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.BackOffices;
public sealed class ConsumerUnitOfWork: BaseUnitOfWork<ConsumerIdentityDbContext, BackOfficeIdentityEntity>,
    IConsumerUnitOfWork<BackOfficeIdentityEntity>
{
    public IConsumerRepository<BackOfficeIdentityEntity> ConsumerRepository { get; }
    public IConsumerRoleRepository<BackOfficeIdentityEntity> ConsumerRoleRepository { get; }

    public ConsumerUnitOfWork(
        IServiceProvider serviceProvider,
        ConsumerIdentityDbContext dbContext,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext): base(dbContext, userIdentityContext)
    {
        #region Repositories
        ConsumerRepository = serviceProvider.GetRequiredService<IConsumerRepository<BackOfficeIdentityEntity>>();
        ConsumerRoleRepository = serviceProvider.GetRequiredService<IConsumerRoleRepository<BackOfficeIdentityEntity>>();
        #endregion
    }

    public async Task ExecuteInTransactionAsync(Func<IConsumerUnitOfWork<BackOfficeIdentityEntity>, CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<Task>(async (uow, ct) =>
        {
            await action(uow, ct);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<IConsumerUnitOfWork<BackOfficeIdentityEntity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (!typeof(IConsumerUnitOfWork<BackOfficeIdentityEntity>).IsInterface)
        {
            throw new InvalidOperationException($"The unit of work type must be an interface");
        }

        if (!typeof(IConsumerUnitOfWork<BackOfficeIdentityEntity>).IsAssignableFrom(this.GetType()))
        {
            throw new InvalidOperationException($"The unit of work type must implement IConsumerUnitOfWork<BackOfficeIdentity>");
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
