using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.ProductAttribute;

public class ProductAttributeExecution :
    BaseDataExecution<CmsDbContext, ProductAttributeEntity>,
    IProductAttributeExecution
{
    public ProductAttributeExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
