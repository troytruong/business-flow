using Microsoft.Extensions.DependencyInjection;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.Exceptions;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.BackOffices;
public sealed class BackOfficeUnitOfWork: BaseUnitOfWork<BackOfficeIdentityDbContext, BackOfficeIdentityEntity>,
    IBackOfficeUnitOfWork<BackOfficeIdentityEntity>
{
    public IBackOfficeUserRepository<BackOfficeIdentityEntity> BackOfficeUserRepository { get; }
    public IBackOfficeRoleRepository<BackOfficeIdentityEntity> BackOfficeRoleRepository { get; }
    public IPartnerRepository<BackOfficeIdentityEntity> PartnerRepository { get; }

    public BackOfficeUnitOfWork(
        IServiceProvider serviceProvider,
        BackOfficeIdentityDbContext dbContext,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext): base(dbContext, userIdentityContext)
    {
        #region Repositories
        BackOfficeUserRepository = serviceProvider.GetRequiredService<IBackOfficeUserRepository<BackOfficeIdentityEntity>>();
        BackOfficeRoleRepository = serviceProvider.GetRequiredService<IBackOfficeRoleRepository<BackOfficeIdentityEntity>>();
        PartnerRepository = serviceProvider.GetRequiredService<IPartnerRepository<BackOfficeIdentityEntity>>();
        #endregion
    }

    public async Task ExecuteInTransactionAsync(Func<IBackOfficeUnitOfWork<BackOfficeIdentityEntity>, CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        await ExecuteInTransactionAsync<Task>(async (uow, ct) =>
        {
            await action(uow, ct);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<IBackOfficeUnitOfWork<BackOfficeIdentityEntity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (!typeof(IBackOfficeUnitOfWork<BackOfficeIdentityEntity>).IsInterface)
        {
            throw new InvalidOperationException($"The unit of work type must be an interface");
        }

        if (!typeof(IBackOfficeUnitOfWork<BackOfficeIdentityEntity>).IsAssignableFrom(this.GetType()))
        {
            throw new InvalidOperationException($"The unit of work type must implement IBackOfficeUnitOfWork<BackOfficeIdentityEntity>");
        }

        try
        {
            return await base.ExecuteInTransactionAsync<BackOfficeUnitOfWork, T>(action, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new RepositoryException("An error occurred while executing the transaction.", ex);
        }
    }
}
