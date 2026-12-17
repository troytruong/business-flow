using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
public interface IConsumerUnitOfWork<TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
    IConsumerRepository<TUserIdentity> ConsumerRepository { get; }
    IConsumerRoleRepository<TUserIdentity> ConsumerRoleRepository { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<IConsumerUnitOfWork<TUserIdentity>, CancellationToken, Task> action, CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<IConsumerUnitOfWork<TUserIdentity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
}