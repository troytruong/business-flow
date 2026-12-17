using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerRole;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IConsumerRoleRepository<TUserIdentity> : IBaseRepository<ConsumerRoleEntity, IConsumerRoleExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
