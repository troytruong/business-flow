using CmsBlazor.Core.Abstracts;
using CmsBlazor.Core.Interfaces;
using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.DataExecutionQueries.ExecutionQueries.NDISSupportCatalogueImport;

public class NDISSupportCatalogueImportExecution : BaseDataExecution<CmsDbContext, NDISSupportCatalogueImportEntity>,
INDISSupportCatalogueImportExecution
{
    public NDISSupportCatalogueImportExecution(
        IBaseIdentityContext security,
        CmsDbContext dbContext) : base(security, dbContext)
    {
    }
}
