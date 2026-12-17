using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Storage.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.CommandHandlers;

public class UploadFileCommandHandler :
    BaseHandler<FileItemResult, FileResponse>,
    IRequestHandler<UploadFileCommand, FileResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<UploadFileCommandHandler> _logger;

    public UploadFileCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IFileStorageService fileStorageService,
        ILogger<UploadFileCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    public async Task<FileResponse> Handle(UploadFileCommand command, CancellationToken cancellationToken)
    {
        // Opaque storage key — never derived from the caller-supplied file name.
        var blobName = $"{Guid.NewGuid()}{Path.GetExtension(command.File.FileName)}";

        try
        {
            // Upload to blob storage BEFORE touching the database: if this throws, nothing
            // is persisted and the failure is clean. If the DB write below fails after a
            // successful upload, the blob is orphaned (acceptable — cleanable later) rather
            // than the reverse (a DB row pointing at a blob that was never written).
            await using (var stream = command.File.OpenReadStream())
            {
                await _fileStorageService.UploadAsync(blobName, stream, command.File.ContentType, cancellationToken);
            }

            var entity = new FileEntity
            {
                FileName = command.File.FileName,
                ContentType = command.File.ContentType,
                SizeInBytes = command.File.Length,
                BlobName = blobName
            };

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.FileRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while uploading file {FileName}.", command.File.FileName);
            return Response.Fail("An error occurred while uploading the file.", FileCommandHandlerErrorCodes.CreationFailed);
        }
    }
}
