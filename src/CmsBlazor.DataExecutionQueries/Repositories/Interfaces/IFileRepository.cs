using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.File;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IFileRepository<TUserIdentity>
: IBaseRepository<FileEntity, IFileExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
