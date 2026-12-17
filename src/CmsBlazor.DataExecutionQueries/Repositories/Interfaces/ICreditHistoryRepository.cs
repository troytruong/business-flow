using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.CreditHistory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface ICreditHistoryRepository<TUserIdentity> : IBaseRepository<CreditHistoryEntity, ICreditHistoryExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
