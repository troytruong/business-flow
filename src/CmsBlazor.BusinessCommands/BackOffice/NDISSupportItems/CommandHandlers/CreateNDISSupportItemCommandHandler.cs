using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.CommandHandlers;

public class CreateNDISSupportItemCommandHandler :
    BaseHandler<NDISSupportItemItemResult, NDISSupportItemResponse>,
    IRequestHandler<CreateNDISSupportItemCommand, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CreateNDISSupportItemCommandHandler> _logger;

    public CreateNDISSupportItemCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CreateNDISSupportItemCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemResponse> Handle(CreateNDISSupportItemCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var entity = new NDISSupportItemEntity
                {
                    SupportItemNumber = command.Request.SupportItemNumber,
                    SupportItemName = command.Request.SupportItemName,
                    NDISRegistrationGroupId = command.Request.NDISRegistrationGroupId,
                    NDISSupportCategoryId = command.Request.NDISSupportCategoryId,
                    Unit = command.Request.Unit,
                    RequiresQuote = command.Request.RequiresQuote,
                    StartDate = command.Request.StartDate,
                    EndDate = command.Request.EndDate,
                    Type = command.Request.Type,
                    CatalogueStatus = command.Request.CatalogueStatus,
                    NonFaceToFaceProvision = command.Request.NonFaceToFaceProvision,
                    ProviderTravel = command.Request.ProviderTravel,
                    ShortNoticeCancellations = command.Request.ShortNoticeCancellations,
                    NdiaRequestedReports = command.Request.NdiaRequestedReports,
                    IrregularSilSupports = command.Request.IrregularSilSupports
                };

                await uow.NDISSupportItemRepository.AddAsync(entity);
                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CreateNDISSupportItemCommand");
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemCommandHandlerErrorCodes.InternalError);
        }
    }
}
