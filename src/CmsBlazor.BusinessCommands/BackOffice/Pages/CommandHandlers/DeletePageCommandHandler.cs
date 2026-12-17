using CmsBlazor.BusinessCommands.BackOffice.Pages.Interfaces.Commands;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.CommandHandlers;

public class DeletePageCommandHandler : 
BaseHandler<PageItemResult, PageResponse>,
IRequestHandler<DeletePageCommand, PageResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeletePageCommandHandler> _logger;

    public DeletePageCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<DeletePageCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PageResponse> Handle(DeletePageCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.PageRepository.Query.QueryById(command.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity != null)
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                try
                {
                    await uow.PageRepository.RemoveAsync(entity);
                    await uow.SaveChangesAsync(ct);
                    return Response.Ok("Page deleted successfully."); // Return true if deletion is successful
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred while deleting the page with ID {PageId}.", command.Id);
                    return Response.Fail("An error occurred while deleting the page.", PageCommandHandlerErrorCodes.DeletionFailed); // Return false if an error occurs during deletion
                }
            }, cancellationToken);
        }

        return Response.Ok("Page not found or already deleted."); // If the entity is not found, we can consider it as already deleted, so we return true.
    }
}
