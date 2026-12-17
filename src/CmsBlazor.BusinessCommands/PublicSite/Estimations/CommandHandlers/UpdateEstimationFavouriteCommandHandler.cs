using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using CmsBlazor.Security.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

public class UpdateEstimationFavouriteCommandHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<UpdateEstimationFavouriteCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<UpdateEstimationFavouriteCommandHandler> _logger;

    public UpdateEstimationFavouriteCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<UpdateEstimationFavouriteCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(UpdateEstimationFavouriteCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;

            // Tracked (not AsNoTracking) so the entity can be mutated and saved. The caller's own --
            // UpdateEstimationFavouriteCommandValidationHandler checked. Only the lines themselves
            // need including; their price values are snapshotted on each line, so
            // ToItemResult() doesn't touch the NDISSupportItemPrice navigation.
            var estimation = await _unitOfWork.EstimationRepository.Query
                .Include(e => e.EstimationSupportItemPrices)
                .FirstAsync(e => e.Id == command.Id, cancellationToken);

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                estimation.IsFavourite = command.Request.IsFavourite;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(estimation.ToItemResult(consumer.Id));
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateEstimationFavouriteCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
