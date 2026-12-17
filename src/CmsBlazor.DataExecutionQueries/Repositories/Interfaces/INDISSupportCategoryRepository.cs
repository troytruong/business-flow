using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportCategory;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISSupportCategoryRepository<TUserIdentity>
: IBaseRepository<NDISSupportCategoryEntity, INDISSupportCategoryExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
