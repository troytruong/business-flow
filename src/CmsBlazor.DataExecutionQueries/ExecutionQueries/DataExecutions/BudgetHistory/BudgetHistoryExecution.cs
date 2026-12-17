using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.BudgetHistory;

public class BudgetHistoryExecution : BaseDataExecution<CmsDbContext, BudgetHistoryEntity>,
IBudgetHistoryExecution
{
    public BudgetHistoryExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
