using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Estimation;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IEstimationRepository<TUserIdentity>
: IBaseRepository<EstimationEntity, IEstimationExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
