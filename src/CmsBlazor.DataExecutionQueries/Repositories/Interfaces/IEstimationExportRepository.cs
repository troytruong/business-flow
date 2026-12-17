using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationExport;
using Microsoft.AspNetCore.Identity;

namespace CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
public interface IEstimationExportRepository<TUserIdentity>
: IBaseRepository<EstimationExportEntity, IEstimationExportExecution, TUserIdentity>
where TUserIdentity : IdentityUser<Guid>
{
}
