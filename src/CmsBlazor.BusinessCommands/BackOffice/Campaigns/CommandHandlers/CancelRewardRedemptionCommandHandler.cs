using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Interfaces.Commands;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Enums;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.CommandHandlers;

// Any admin may cancel a redemption that's still Pending -- stopping spending is always safe. Its
// slot goes back to the campaign's limit. Pending -> Cancelled is a conditional update, so it can't
// race a payout: whichever claims it first wins, and a paid redemption stays paid.
public class CancelRewardRedemptionCommandHandler :
    BaseHandler<RewardRedemptionItemResult, RewardRedemptionResponse>,
    IRequestHandler<CancelRewardRedemptionCommand, RewardRedemptionResponse>
{
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<CancelRewardRedemptionCommandHandler> _logger;

    public CancelRewardRedemptionCommandHandler(
        IServiceProvider serviceProvider,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        ILogger<CancelRewardRedemptionCommandHandler> logger)
        : base(serviceProvider)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<RewardRedemptionResponse> Handle(CancelRewardRedemptionCommand command, CancellationToken cancellationToken)
    {
        try
        {
            // It exists in that campaign and was Pending -- CancelRewardRedemptionCommandValidationHandler
            // checked; the move is conditional on it still being Pending.
            var cancelled = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var now = DateTime.UtcNow;
                var moved = await uow.RewardRedemptionRepository.Query
                    .Where(r => r.Id == command.RedemptionId && r.Status == RewardRedemptionStatus.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.Status, RewardRedemptionStatus.Cancelled)
                        .SetProperty(r => r.ModifiedDate, now), ct);
                if (moved > 0)
                {
                    await uow.CampaignRepository.Query
                        .Where(c => c.Id == command.CampaignId && c.IssuedRedemptions > 0)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(c => c.IssuedRedemptions, c => c.IssuedRedemptions - 1)
                            .SetProperty(c => c.ModifiedDate, now), ct);
                }

                return moved > 0;
            }, cancellationToken);

            if (!cancelled)
            {
                // A payout claimed it meanwhile.
                var status = await _unitOfWork.RewardRedemptionRepository.Query
                    .AsNoTracking()
                    .Where(r => r.Id == command.RedemptionId)
                    .Select(r => r.Status)
                    .FirstAsync(cancellationToken);
                return Response.Fail($"Only a pending redemption can be cancelled -- this one is {status}.", CampaignCommandHandlerErrorCodes.ValidationFailed);
            }

            return await ToResponseAsync(_unitOfWork.RewardRedemptionRepository.Query
                .AsNoTracking()
                .Where(r => r.Id == command.RedemptionId)
                .ToItemResultQueryable(), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while handling CancelRewardRedemptionCommand for {RedemptionId}", command.RedemptionId);
            return Response.Fail("An error occurred while processing the request.", CampaignCommandHandlerErrorCodes.InternalError);
        }
    }
}
