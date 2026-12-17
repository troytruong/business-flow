using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSupportItemPrice;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IEstimationSupportItemPriceRepository<TUserIdentity>
: IBaseRepository<EstimationSupportItemPriceEntity, IEstimationSupportItemPriceExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
