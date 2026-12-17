using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Queries;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Storage.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.QueryHandlers;

// Deliberately does NOT inherit BaseHandler — see FileDownloadResult for why. Returns null
// when the file's metadata row doesn't exist (soft-deleted or never existed) OR when the
// row exists but its blob is missing (an inconsistent state); the controller maps both to 404.
public class GetFileDownloadQueryHandler : IRequestHandler<GetFileDownloadQuery, FileDownloadResult>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<GetFileDownloadQueryHandler> _logger;

    public GetFileDownloadQueryHandler(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IFileStorageService fileStorageService,
        ILogger<GetFileDownloadQueryHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<FileDownloadResult> Handle(GetFileDownloadQuery query, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.FileRepository.Query
            .AsNoTracking()
            .QueryById(query.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity == null)
        {
            return null;
        }

        var content = await _fileStorageService.DownloadAsync(entity.BlobName, cancellationToken);
        if (content == null)
        {
            _logger.LogError(
                "File {FileId} has a metadata row but its blob {BlobName} is missing from storage.",
                entity.Id, entity.BlobName);
            return null;
        }

        return new FileDownloadResult
        {
            Content = content,
            ContentType = entity.ContentType,
            FileName = entity.FileName
        };
    }
}
