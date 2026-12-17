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

// Owner-only, same gate as UpdateEstimationFavouriteCommandHandler (OwnerId == caller) -- any
// consumer who owns an estimation may rename it. An empty/whitespace request clears the alias back
// to null (falls back to the CreatedDate-only display on My Estimates) rather than storing an
// empty string.
public class UpdateEstimationAliasNameCommandHandler :
    BaseHandler<EstimationItemResult, EstimationResponse>,
    IRequestHandler<UpdateEstimationAliasNameCommand, EstimationResponse>
{
    private readonly ICmsUnitOfWork<ConsumerIdentityEntity> _unitOfWork;
    private readonly IIdentityContext<ConsumerIdentityEntity> _identityContext;
    private readonly ILogger<UpdateEstimationAliasNameCommandHandler> _logger;

    public UpdateEstimationAliasNameCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<ConsumerIdentityEntity> unitOfWork,
        IIdentityContext<ConsumerIdentityEntity> identityContext,
        ILogger<UpdateEstimationAliasNameCommandHandler> logger) : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _identityContext = identityContext;
        _logger = logger;
    }

    public async Task<EstimationResponse> Handle(UpdateEstimationAliasNameCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var consumer = _identityContext.CurrentUser;

            // Tracked (not AsNoTracking) so the entity can be mutated and saved. The caller's own --
            // UpdateEstimationAliasNameCommandValidationHandler checked.
            var estimation = await _unitOfWork.EstimationRepository.Query
                .Include(e => e.EstimationSupportItemPrices)
                .Include(e => e.SharedConsumers)
                .FirstAsync(e => e.Id == command.Id, cancellationToken);

            var aliasName = command.Request.AliasName?.Trim();

            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                estimation.AliasName = string.IsNullOrEmpty(aliasName) ? null : aliasName;

                await uow.SaveChangesAsync(ct);

                return await ToResponseAsync(estimation.ToItemResult(consumer.Id));
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling UpdateEstimationAliasNameCommand for {Id}", command.Id);
            return Response.Fail("An error occurred while processing the request.", EstimationCommandHandlerErrorCodes.InternalError);
        }
    }
}
