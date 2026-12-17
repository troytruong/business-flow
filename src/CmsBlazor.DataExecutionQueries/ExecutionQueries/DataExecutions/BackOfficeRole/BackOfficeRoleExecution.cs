using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using BackOfficeRoleEntity = CmsBlazor.Database.BackOfficeIdentity.Entities.BackOfficeRoleEntity;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.BackOfficeRole;

public class BackOfficeRoleExecution : BaseDataExecution<BackOfficeIdentityDbContext, BackOfficeRoleEntity>,
    IBackOfficeRoleExecution
{
    public BackOfficeRoleExecution(
        IBaseIdentityContext security,
        BackOfficeIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
