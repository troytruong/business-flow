using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.CommandHandlers;

public class UpdateNDISSupportItemPriceCommandHandler :
    BaseHandler<NDISSupportItemPriceItemResult, NDISSupportItemPriceResponse>,
    IRequestHandler<UpdateNDISSupportItemPriceCommand, NDISSupportItemPriceResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateNDISSupportItemPriceCommandHandler> _logger;

    public UpdateNDISSupportItemPriceCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateNDISSupportItemPriceCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPriceResponse> Handle(UpdateNDISSupportItemPriceCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISSupportItemPriceRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                entity.NDISSupportItemId = command.Request.NDISSupportItemId;
                entity.Jurisdiction = command.Request.Jurisdiction;
                entity.PriceLimit = command.Request.PriceLimit;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateNDISSupportItemPriceCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemPriceCommandHandlerErrorCodes.InternalError);
        }
    }
}
