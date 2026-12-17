using CmsBlazor.Database.Cms.DbContexts;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Security.Interfaces;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.File;
using CmsBlazor.DataExecutionQueries.Repositories.Interfaces;

namespace CmsBlazor.DataExecutionQueries.Repositories.BackOffices;
public sealed class FileRepository :
BaseRepository<FileEntity, FileExecution, BackOfficeIdentityEntity>,
IFileRepository<BackOfficeIdentityEntity>
{
    public FileRepository(
        IServiceProvider serviceProvider,
        IIdentityContext<BackOfficeIdentityEntity> userIdentityContext,
        CmsDbContext dbContext
        )
        : base(serviceProvider, userIdentityContext, dbContext)
    {
    }
}
