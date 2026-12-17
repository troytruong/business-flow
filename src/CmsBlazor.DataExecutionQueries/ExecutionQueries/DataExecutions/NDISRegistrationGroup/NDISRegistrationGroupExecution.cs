using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISRegistrationGroup;

public class NDISRegistrationGroupExecution : BaseDataExecution<CmsDbContext, NDISRegistrationGroupEntity>,
INDISRegistrationGroupExecution
{
    public NDISRegistrationGroupExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
