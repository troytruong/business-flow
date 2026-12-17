using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.VariantAttributeValue;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IVariantAttributeValueRepository<TUserIdentity> : IBaseRepository<VariantAttributeValueEntity, IVariantAttributeValueExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
