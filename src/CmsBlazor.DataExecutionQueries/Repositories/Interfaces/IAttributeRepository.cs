using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Attribute;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IAttributeRepository<TUserIdentity> : IBaseRepository<AttributeEntity, IAttributeExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
