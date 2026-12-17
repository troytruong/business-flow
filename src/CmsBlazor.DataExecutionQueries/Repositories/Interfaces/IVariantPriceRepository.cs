using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.VariantPrice;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IVariantPriceRepository<TUserIdentity> : IBaseRepository<VariantPriceEntity, IVariantPriceExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
