using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.Page;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IPageRepository<TUserIdentity> 
: IBaseRepository<PageEntity, IPageExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}