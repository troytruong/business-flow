using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.UnitType;

public class UnitTypeExecution :
    BaseDataExecution<CmsDbContext, UnitTypeEntity>,
    IUnitTypeExecution
{
    public UnitTypeExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
