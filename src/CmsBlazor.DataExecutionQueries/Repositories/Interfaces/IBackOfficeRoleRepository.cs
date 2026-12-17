using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.BackOfficeRole;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IBackOfficeRoleRepository<TUserIdentity> : IBaseRepository<BackOfficeRoleEntity, IBackOfficeRoleExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
