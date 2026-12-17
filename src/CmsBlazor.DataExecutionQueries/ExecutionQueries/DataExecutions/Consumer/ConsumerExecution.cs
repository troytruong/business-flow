using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.ConsumerIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.Consumer;

public class ConsumerExecution : BaseDataExecution<ConsumerIdentityDbContext, ConsumerIdentityEntity>,
IConsumerExecution
{
    public ConsumerExecution(
        IBaseIdentityContext security,
        ConsumerIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
