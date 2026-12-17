using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Credit;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ICreditRepository<TUserIdentity> : IBaseRepository<CreditEntity, ICreditExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
