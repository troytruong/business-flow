using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Budget;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IBudgetRepository<TUserIdentity> : IBaseRepository<BudgetEntity, IBudgetExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
