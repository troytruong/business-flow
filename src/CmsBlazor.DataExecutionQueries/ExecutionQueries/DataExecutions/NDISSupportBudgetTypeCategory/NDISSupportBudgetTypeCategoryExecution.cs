using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetTypeCategory;

public class NDISSupportBudgetTypeCategoryExecution : BaseDataExecution<CmsDbContext, NDISSupportBudgetTypeCategoryEntity>,
INDISSupportBudgetTypeCategoryExecution
{
    public NDISSupportBudgetTypeCategoryExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
