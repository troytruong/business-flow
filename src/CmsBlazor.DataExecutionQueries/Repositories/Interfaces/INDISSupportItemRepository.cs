using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportItem;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISSupportItemRepository<TUserIdentity>
: IBaseRepository<NDISSupportItemEntity, INDISSupportItemExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
