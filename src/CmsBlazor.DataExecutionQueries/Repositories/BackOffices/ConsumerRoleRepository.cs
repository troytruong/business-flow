using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerRole;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class ConsumerRoleRepository :
BaseRepository<ConsumerRoleEntity, ConsumerRoleExecution, BackOfficeIdentityEntity>,
IConsumerRoleRepository<BackOfficeIdentityEntity>
{
    public ConsumerRoleRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        ConsumerIdentityDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
