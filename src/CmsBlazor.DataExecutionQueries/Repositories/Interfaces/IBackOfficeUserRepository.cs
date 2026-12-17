using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.BackOfficeUser;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IBackOfficeUserRepository<TUserIdentity> : IBaseRepository<BackOfficeIdentityEntity, IBackOfficeUserExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}