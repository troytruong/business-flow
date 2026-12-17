using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportBudgetType;

public class NDISSupportBudgetTypeExecution : BaseDataExecution<CmsDbContext, NDISSupportBudgetTypeEntity>,
INDISSupportBudgetTypeExecution
{
    public NDISSupportBudgetTypeExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
