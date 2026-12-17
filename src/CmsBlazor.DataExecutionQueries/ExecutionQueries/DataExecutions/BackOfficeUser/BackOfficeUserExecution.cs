using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.BackOfficeUser;

public class BackOfficeUserExecution : BaseDataExecution<BackOfficeIdentityDbContext, BackOfficeIdentityEntity>,
IBackOfficeUserExecution
{
    public BackOfficeUserExecution(
        IBaseIdentityContext security,
        BackOfficeIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
