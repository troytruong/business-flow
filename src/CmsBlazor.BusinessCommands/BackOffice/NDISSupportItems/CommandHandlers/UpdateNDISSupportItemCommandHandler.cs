using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.ExecutionQueries.QueryExtensions;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.CommandHandlers;

public class UpdateNDISSupportItemCommandHandler :
    BaseHandler<NDISSupportItemItemResult, NDISSupportItemResponse>,
    IRequestHandler<UpdateNDISSupportItemCommand, NDISSupportItemResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<UpdateNDISSupportItemCommandHandler> _logger;

    public UpdateNDISSupportItemCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<UpdateNDISSupportItemCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<NDISSupportItemResponse> Handle(UpdateNDISSupportItemCommand command, CancellationToken cancellationToken)
    {
        var entity = await _unitOfWork.NDISSupportItemRepository.Query
            .QueryById(command.Id)
            .FirstAsync(cancellationToken); // it exists -- its validation handler checked

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                entity.SupportItemNumber = command.Request.SupportItemNumber;
                entity.SupportItemName = command.Request.SupportItemName;
                entity.NDISRegistrationGroupId = command.Request.NDISRegistrationGroupId;
                entity.NDISSupportCategoryId = command.Request.NDISSupportCategoryId;
                entity.Unit = command.Request.Unit;
                entity.RequiresQuote = command.Request.RequiresQuote;
                entity.StartDate = command.Request.StartDate;
                entity.EndDate = command.Request.EndDate;
                entity.Type = command.Request.Type;
                entity.CatalogueStatus = command.Request.CatalogueStatus;
                entity.NonFaceToFaceProvision = command.Request.NonFaceToFaceProvision;
                entity.ProviderTravel = command.Request.ProviderTravel;
                entity.ShortNoticeCancellations = command.Request.ShortNoticeCancellations;
                entity.NdiaRequestedReports = command.Request.NdiaRequestedReports;
                entity.IrregularSilSupports = command.Request.IrregularSilSupports;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(entity.ToItemResult());
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateNDISSupportItemCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", NDISSupportItemCommandHandlerErrorCodes.InternalError);
        }
    }
}
