using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.BudgetHistory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IBudgetHistoryRepository<TUserIdentity> : IBaseRepository<BudgetHistoryEntity, IBudgetHistoryExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
