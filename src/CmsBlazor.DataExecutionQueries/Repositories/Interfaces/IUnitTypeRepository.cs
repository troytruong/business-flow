using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.UnitType;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

public interface IUnitTypeRepository<TUserIdentity> : IBaseRepository<UnitTypeEntity, IUnitTypeExecution, TUserIdentity>
    where TUserIdentity : IdentityUser<Guid>
{
}
