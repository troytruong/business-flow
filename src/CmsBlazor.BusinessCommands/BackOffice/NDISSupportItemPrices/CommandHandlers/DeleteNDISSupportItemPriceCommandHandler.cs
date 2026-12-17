using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.CommandHandlers;

public class DeleteNDISSupportItemPriceCommandHandler :
    BaseHandler<NDISSupportItemPriceItemResult, NDISSupportItemPriceResponse>,
    IRequestHandler<DeleteNDISSupportItemPriceCommand, NDISSupportItemPriceResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<DeleteNDISSupportItemPriceCommandHandler> _logger;

    public DeleteNDISSupportItemPriceCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<DeleteNDISSupportItemPriceCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPriceResponse> Handle(DeleteNDISSupportItemPriceCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISSupportItemPriceRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                await uow.NDISSupportItemPriceRepository.RemoveAsync(entity);
                await uow.SaveChangesAsync(ct);
                return Response.Ok("Support item price deleted successfully.");
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while deleting the support item price with ID {Id}.", command.Id);
            return Response.Fail("An error occurred while deleting the support item price.", NDISSupportItemPriceCommandHandlerErrorCodes.DeletionFailed);
        }
    }
}
