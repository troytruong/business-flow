using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;
using CmsBlazor.Database.ConsumerIdentity.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.ConsumerRole;

public class ConsumerRoleExecution : BaseDataExecution<ConsumerIdentityDbContext, ConsumerRoleEntity>,
    IConsumerRoleExecution
{
    public ConsumerRoleExecution(
        IBaseIdentityContext security,
        ConsumerIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
