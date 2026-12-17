using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportCategory;

public class NDISSupportCategoryExecution : BaseDataExecution<CmsDbContext, NDISSupportCategoryEntity>,
INDISSupportCategoryExecution
{
    public NDISSupportCategoryExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
