using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportItem;

public class NDISSupportItemExecution : BaseDataExecution<CmsDbContext, NDISSupportItemEntity>,
INDISSupportItemExecution
{
    public NDISSupportItemExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
