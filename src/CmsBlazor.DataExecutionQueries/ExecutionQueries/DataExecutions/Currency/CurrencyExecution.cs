using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.Currency;

public class CurrencyExecution :
    BaseDataExecution<CmsDbContext, CurrencyEntity>,
    ICurrencyExecution
{
    public CurrencyExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
