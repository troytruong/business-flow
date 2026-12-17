using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportItemPrice;

public class NDISSupportItemPriceExecution : BaseDataExecution<CmsDbContext, NDISSupportItemPriceEntity>,
INDISSupportItemPriceExecution
{
    public NDISSupportItemPriceExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
