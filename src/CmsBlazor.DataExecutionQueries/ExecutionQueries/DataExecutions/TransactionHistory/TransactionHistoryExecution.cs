using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.TransactionHistory;

public class TransactionHistoryExecution :
    BaseDataExecution<CmsDbContext, TransactionHistoryEntity>,
    ITransactionHistoryExecution
{
    public TransactionHistoryExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
