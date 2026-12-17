using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.CommandHandlers;

public class DeleteNDISSupportItemCommandHandler :
    BaseHandler<NDISSupportItemItemResult, NDISSupportItemResponse>,
    IRequestHandler<DeleteNDISSupportItemCommand, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteNDISSupportItemCommandHandler> _logger;

    public DeleteNDISSupportItemCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteNDISSupportItemCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemResponse> Handle(DeleteNDISSupportItemCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISSupportItemRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        // Prices cascade-delete at the DB level (OnDelete(DeleteBehavior.Cascade)), but this is a
        // soft delete (RemoveAsync), so nothing actually cascades here — prices are left as-is,
        // orphaned only in the sense that their parent is now hidden by the soft-delete filter.
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.NDISSupportItemRepository.RemoveAsync(entity);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("Support item deleted successfully.");
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while deleting the support item with ID {Id}.", command.Id);
            return Response.Fail("An error occurred while deleting the support item.", NDISSupportItemCommandHandlerErrorCodes.DeletionFailed);
        }
    }
}
