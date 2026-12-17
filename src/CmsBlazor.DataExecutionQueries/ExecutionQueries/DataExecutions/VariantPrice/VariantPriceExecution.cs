using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.VariantPrice;

public class VariantPriceExecution :
    BaseDataExecution<CmsDbContext, VariantPriceEntity>,
    IVariantPriceExecution
{
    public VariantPriceExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
