using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSharedConsumer;

public class EstimationSharedConsumerExecution : BaseDataExecution<CmsDbContext, EstimationSharedConsumerEntity>,
IEstimationSharedConsumerExecution
{
    public EstimationSharedConsumerExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
