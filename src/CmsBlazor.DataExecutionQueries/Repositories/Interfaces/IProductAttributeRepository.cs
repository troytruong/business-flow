using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ProductAttribute;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IProductAttributeRepository<TUserIdentity> : IBaseRepository<ProductAttributeEntity, IProductAttributeExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
