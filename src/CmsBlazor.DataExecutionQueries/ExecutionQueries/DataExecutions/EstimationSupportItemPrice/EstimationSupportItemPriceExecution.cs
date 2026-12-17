using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.EstimationSupportItemPrice;

public class EstimationSupportItemPriceExecution : BaseDataExecution<CmsDbContext, EstimationSupportItemPriceEntity>,
IEstimationSupportItemPriceExecution
{
    public EstimationSupportItemPriceExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
