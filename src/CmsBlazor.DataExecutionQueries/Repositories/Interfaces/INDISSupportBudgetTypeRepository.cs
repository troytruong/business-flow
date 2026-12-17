using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetType;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISSupportBudgetTypeRepository<TUserIdentity>
: IBaseRepository<NDISSupportBudgetTypeEntity, INDISSupportBudgetTypeExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
