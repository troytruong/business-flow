using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetTypeCategory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISSupportBudgetTypeCategoryRepository<TUserIdentity>
: IBaseRepository<NDISSupportBudgetTypeCategoryEntity, INDISSupportBudgetTypeCategoryExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
