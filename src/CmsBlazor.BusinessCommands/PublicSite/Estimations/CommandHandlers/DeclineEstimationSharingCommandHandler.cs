using CmsBlazor.BusinessCommands.PublicSite.Estimations.Interfaces.Commands;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Enums;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs;
using CmsBlazor.BusinessCommands.PublicSite.Estimations.Models.Responses.DTOs.Transformations;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.ConsumerIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.PublicSite.Estimations.CommandHandlers;

// Anonymous by design -- the invited person may never have created an account, so InviteToken
// (mailed to them directly, see InviteSharedConsumerCommandHandler) is the only credential
// available and the only one checked here. Works whether the row is still pending or has since
// resolved to a real ConsumerId (e.g. they registered separately, without using the register
// link) -- "remove me from this share" is a valid ask either way, and the token was only ever
// handed to the one person it's about.
public class DeclineEstimationSharingCommandHandler :
    BaseHandler<EstimationSharedConsumerItemResult, EstimationSharedConsumerResponse>,
    IRequestHandler<DeclineEstimationSharingCommand, EstimationSharedConsumerResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly ILogger<DeclineEstimationSharingCommandHandler> _logger;

    public DeclineEstimationSharingCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        ILogger<DeclineEstimationSharingCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<EstimationSharedConsumerResponse> Handle(DeclineEstimationSharingCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // The token names a sharing -- DeclineEstimationSharingCommandValidationHandler checked.
            var token = command.Token.Trim();
            var sharedConsumer = await _unitOfWork.EstimationSharedConsumerRepository.Query
                .FirstAsync(a => a.InviteToken == token, cancellationToken);

            var itemResult = sharedConsumer.ToItemResult();

            await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                // Hard delete via the repository (not the in-memory-collection removal
                // RemoveSharedConsumerFromEstimationCommandHandler uses) -- the parent estimation
                // was never loaded here, only this one row by its token.
                await uow.EstimationSharedConsumerRepository.DeleteAsync(sharedConsumer);
                await uow.SaveChangesAsync(ct);
            }, cancellationToken);

            return await ToResponseAsync(itemResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling DeclineEstimationSharingCommand");
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
