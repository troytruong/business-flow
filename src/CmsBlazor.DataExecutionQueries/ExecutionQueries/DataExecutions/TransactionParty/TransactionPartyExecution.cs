using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.TransactionParty;

public class TransactionPartyExecution :
    BaseDataExecution<CmsDbContext, TransactionPartyEntity>,
    ITransactionPartyExecution
{
    public TransactionPartyExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
