using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.ProductVariant;

public class ProductVariantExecution :
    BaseDataExecution<CmsDbContext, ProductVariantEntity>,
    IProductVariantExecution
{
    public ProductVariantExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
