using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSharedConsumer;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IEstimationSharedConsumerRepository<TUserIdentity>
: IBaseRepository<EstimationSharedConsumerEntity, IEstimationSharedConsumerExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
