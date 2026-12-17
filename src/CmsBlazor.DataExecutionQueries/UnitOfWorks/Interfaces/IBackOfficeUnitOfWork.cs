using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
public interface IBackOfficeUnitOfWork<TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
    IBackOfficeUserRepository<TUserIdentity> BackOfficeUserRepository { get; }
    IBackOfficeRoleRepository<TUserIdentity> BackOfficeRoleRepository { get; }
    IPartnerRepository<TUserIdentity> PartnerRepository { get; }

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<IBackOfficeUnitOfWork<TUserIdentity>, CancellationToken, Task> action, CancellationToken cancellationToken = default);
    Task<T> ExecuteInTransactionAsync<T>(Func<IBackOfficeUnitOfWork<TUserIdentity>, CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
}