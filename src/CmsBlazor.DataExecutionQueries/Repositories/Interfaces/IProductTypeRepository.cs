using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ProductType;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IProductTypeRepository<TUserIdentity> : IBaseRepository<ProductTypeEntity, IProductTypeExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
