using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.BackOfficeIdentity.DbContexts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.Partner;

public class PartnerExecution : BaseDataExecution<BackOfficeIdentityDbContext, PartnerEntity>,
IPartnerExecution
{
    public PartnerExecution(
        IBaseIdentityContext security,
        BackOfficeIdentityDbContext dbContext) : base(security, dbContext)
    {
    }
}
