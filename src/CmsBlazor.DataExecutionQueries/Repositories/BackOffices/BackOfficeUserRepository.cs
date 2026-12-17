using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.BackOfficeUser;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class BackOfficeUserRepository : 
BaseRepository<BackOfficeIdentityEntity, BackOfficeUserExecution, BackOfficeIdentityEntity>, 
IBackOfficeUserRepository<BackOfficeIdentityEntity>
{
    public BackOfficeUserRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        BackOfficeIdentityDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}