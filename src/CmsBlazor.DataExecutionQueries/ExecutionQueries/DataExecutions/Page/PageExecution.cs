using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Core.Interfaces;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.Page;

public class PageExecution : BaseDataExecution<CmsDbContext, PageEntity>,
IPageExecution
{
    public PageExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
