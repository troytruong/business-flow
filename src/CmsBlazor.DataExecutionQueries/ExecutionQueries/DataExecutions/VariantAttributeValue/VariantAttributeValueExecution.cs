using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.VariantAttributeValue;

public class VariantAttributeValueExecution :
    BaseDataExecution<CmsDbContext, VariantAttributeValueEntity>,
    IVariantAttributeValueExecution
{
    public VariantAttributeValueExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
