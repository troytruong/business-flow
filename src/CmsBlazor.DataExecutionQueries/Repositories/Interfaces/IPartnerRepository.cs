using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Partner;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IPartnerRepository<TUserIdentity> : IBaseRepository<PartnerEntity, IPartnerExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
