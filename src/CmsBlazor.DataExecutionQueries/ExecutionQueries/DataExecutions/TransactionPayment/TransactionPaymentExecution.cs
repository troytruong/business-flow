using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.TransactionPayment;

public class TransactionPaymentExecution :
    BaseDataExecution<CmsDbContext, TransactionPaymentEntity>,
    ITransactionPaymentExecution
{
    public TransactionPaymentExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
