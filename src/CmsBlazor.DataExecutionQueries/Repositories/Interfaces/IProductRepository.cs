using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Product;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IProductRepository<TUserIdentity> : IBaseRepository<ProductEntity, IProductExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
