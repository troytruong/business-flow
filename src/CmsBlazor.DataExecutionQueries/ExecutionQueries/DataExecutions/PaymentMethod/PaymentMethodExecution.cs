using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.PaymentMethod;

public class PaymentMethodExecution :
    BaseDataExecution<CmsDbContext, PaymentMethodEntity>,
    IPaymentMethodExecution
{
    public PaymentMethodExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
