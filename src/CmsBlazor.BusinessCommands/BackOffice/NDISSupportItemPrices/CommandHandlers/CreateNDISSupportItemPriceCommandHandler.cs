using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItemPrices.CommandHandlers;

public class CreateNDISSupportItemPriceCommandHandler :
    BaseHandler<NDISSupportItemPriceItemResult, NDISSupportItemPriceResponse>,
    IRequestHandler<CreateNDISSupportItemPriceCommand, NDISSupportItemPriceResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateNDISSupportItemPriceCommandHandler> _logger;

    public CreateNDISSupportItemPriceCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateNDISSupportItemPriceCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemPriceResponse> Handle(CreateNDISSupportItemPriceCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var entity = new NDISSupportItemPriceEntity
                {
                    NDISSupportItemId = command.Request.NDISSupportItemId,
                    Jurisdiction = command.Request.Jurisdiction,
                    PriceLimit = command.Request.PriceLimit
                };

                await uow.NDISSupportItemPriceRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateNDISSupportItemPriceCommand");
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemPriceCommandHandlerErrorCodes.InternalError);
        }
    }
}
