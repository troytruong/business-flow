using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.BackOfficeRole;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Security.Interfaces;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;

public sealed class BackOfficeRoleRepository :
    BaseRepository<BackOfficeRoleEntity, BackOfficeRoleExecution, BackOfficeIdentityEntity>,
    IBackOfficeRoleRepository<BackOfficeIdentityEntity>
{
    public BackOfficeRoleRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        BackOfficeIdentityDbContext dbContext)
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
