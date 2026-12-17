using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.BackgroundJobs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Storage.Interfaces;
using Hangfire;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportCatalogueImports.CommandHandlers;

public class UploadNDISSupportCatalogueImportCommandHandler :
    BaseHandler<NDISSupportCatalogueImportItemResult, NDISSupportCatalogueImportResponse>,
    IRequestHandler<UploadNDISSupportCatalogueImportCommand, NDISSupportCatalogueImportResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly IFileStorageService _fileStorageService;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly ILogger<UploadNDISSupportCatalogueImportCommandHandler> _logger;

    public UploadNDISSupportCatalogueImportCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IFileStorageService fileStorageService,
        IBackgroundJobClient backgroundJobClient,
        ILogger<UploadNDISSupportCatalogueImportCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _fileStorageService = fileStorageService;
        _backgroundJobClient = backgroundJobClient;
        _logger = logger;
    }

    public async Task<NDISSupportCatalogueImportResponse> Handle(UploadNDISSupportCatalogueImportCommand command, CancellationToken cancellationToken)
    {
        // Opaque storage key — never derived from the caller-supplied file name, same convention as Files.
        var blobName = $"{Guid.NewGuid()}{Path.GetExtension(command.File.FileName)}";

        try
        {
            // Upload BEFORE touching the database — same failure-mode reasoning as UploadFileCommandHandler:
            // an orphaned blob with no metadata row is recoverable; the reverse is not.
            await using (var stream = command.File.OpenReadStream())
            {
                await _fileStorageService.UploadAsync(blobName, stream, command.File.ContentType, cancellationToken);
            }

            var entity = new NDISSupportCatalogueImportEntity
            {
                FileName = command.File.FileName,
                ContentType = command.File.ContentType,
                BlobName = blobName
            };

            var response = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.NDISSupportCatalogueImportRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);
                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);

            // Enqueued only after ExecuteInTransactionAsync returns, i.e. after the transaction
            // commits — enqueuing from inside the lambda would race the job against the commit,
            // since Hangfire could dequeue and start processing before this transaction lands.
            _backgroundJobClient.Enqueue<NDISSupportCatalogueImportProcessor>(p => p.ProcessAsync(entity.Id));

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while uploading the support catalogue import file {FileName}.", command.File.FileName);
            return Response.Fail("An error occurred while uploading the file.", NDISSupportCatalogueImportCommandHandlerErrorCodes.CreationFailed);
        }
    }
}
