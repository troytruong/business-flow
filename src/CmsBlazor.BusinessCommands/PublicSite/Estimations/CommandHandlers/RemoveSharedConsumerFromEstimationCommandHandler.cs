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

public class RemoveSharedConsumerFromEstimationCommandHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<RemoveSharedConsumerFromEstimationCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<RemoveSharedConsumerFromEstimationCommandHandler> _logger;

    public RemoveSharedConsumerFromEstimationCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<RemoveSharedConsumerFromEstimationCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(RemoveSharedConsumerFromEstimationCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;

            // The caller's own, and the consumer is assigned to it --
            // RemoveSharedConsumerFromEstimationCommandValidationHandler checked.
            var estimation = await _unitOfWork.EstimationRepository.Query
                .Include(e => e.EstimationSupportItemPrices)
                .Include(e => e.SharedConsumers)
                .FirstAsync(e => e.Id == command.EstimationId, cancellationToken);

            var sharedConsumer = estimation.SharedConsumers.First(a => a.Id == command.SharedConsumerId);

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                estimation.SharedConsumers.Remove(sharedConsumer);

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(estimation.ToItemResult(consumer.Id));
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling RemoveSharedConsumerFromEstimationCommand for {EstimationId}", command.EstimationId);
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
