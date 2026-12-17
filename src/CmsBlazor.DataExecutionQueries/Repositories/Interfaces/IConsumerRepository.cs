using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Consumer;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IConsumerRepository<TUserIdentity> : IBaseRepository<ConsumerIdentityEntity, IConsumerExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
    Task<string> GenerateNextConsumerClientIdAsync(CancellationToken cancellationToken = default);
}