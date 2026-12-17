using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISRegistrationGroup;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISRegistrationGroupRepository<TUserIdentity>
: IBaseRepository<NDISRegistrationGroupEntity, INDISRegistrationGroupExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
