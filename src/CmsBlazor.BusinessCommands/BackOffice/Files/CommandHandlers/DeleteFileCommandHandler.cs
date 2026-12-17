using CmsBlazor.BusinessCommands.BackOffice.Files.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Files.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.CommandHandlers;

public class DeleteFileCommandHandler :
    BaseHandler<FileItemResult, FileResponse>,
    IRequestHandler<DeleteFileCommand, FileResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteFileCommandHandler> _logger;

    public DeleteFileCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteFileCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<FileResponse> Handle(DeleteFileCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.FileRepository.Query.QueryById(command.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity == null)
        {
            return Response.Ok("File not found or already deleted.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
        {
            try
            {
                // Soft delete only — mirrors Pages/Users/Partners. The underlying blob is
                // intentionally left in storage (reversible, matches RemoveAsync semantics);
                // it isn't purged unless/until a hard-delete path is added.
                await uow.FileRepository.RemoveAsync(entity);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("File deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the file with ID {FileId}.", command.Id);
                return Response.Fail("An error occurred while deleting the file.", FileCommandHandlerErrorCodes.DeletionFailed);
            }
        }, cancellationToken);
    }
}
