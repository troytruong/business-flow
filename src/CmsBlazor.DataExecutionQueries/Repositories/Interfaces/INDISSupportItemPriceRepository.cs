using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportItemPrice;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISSupportItemPriceRepository<TUserIdentity>
: IBaseRepository<NDISSupportItemPriceEntity, INDISSupportItemPriceExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
