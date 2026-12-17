using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportCatalogueImport;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface INDISSupportCatalogueImportRepository<TUserIdentity>
: IBaseRepository<NDISSupportCatalogueImportEntity, INDISSupportCatalogueImportExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
