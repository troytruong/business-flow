using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.CreditHistory;

public class CreditHistoryExecution :
    BaseDataExecution<CmsDbContext, CreditHistoryEntity>,
    ICreditHistoryExecution
{
    public CreditHistoryExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
