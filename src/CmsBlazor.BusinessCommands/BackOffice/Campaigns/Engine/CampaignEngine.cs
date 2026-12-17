using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// Runs every campaign -- the recurring CampaignProcessor and "Process now" both call RunAsync. It
// only orchestrates:
//   1. close   -- campaigns whose end has passed are marked Ended;
//   2. per trigger, its CampaignTriggerPipeline -- discover its events, evaluate them, check the
//      payouts they earned -- isolated, so one trigger failing never stops the others;
//   3. pay     -- everything the triggers cleared, oldest first across all of them (RewardPayer).
//
// Who does what:
//   ICampaignTrigger   what differs per CampaignTriggerType (events, facts, payout checks)
//   CampaignMatcher    which campaigns an event fires, by which rule (pure)
//   RewardIssuer       claims an event and issues its redemptions (once-per-consumer, the limit)
//   RewardPayer        pays a redemption by one Reward transaction, or declines it
//
// Concurrency without locks, so "Process now" is safe beside the schedule: claiming an event, the
// limit counter, once-per-consumer and claiming a payout are each a conditional update or a unique
// index -- of two racing runs one does the work and the other writes nothing.
//
// A job has no HttpContext: nothing here reads the current user. The funder is the acting user for
// what money moves.
public sealed class CampaignEngine
{
    private readonly CampaignTriggerRegistry _triggers;
    private readonly CampaignTriggerPipeline _pipeline;
    private readonly RewardPayer _payer;
    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;

    public CampaignEngine(
        CampaignTriggerRegistry triggers,
        CampaignTriggerPipeline pipeline,
        RewardPayer payer,
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork)
    {
        _triggers = triggers;
        _pipeline = pipeline;
        _payer = payer;
        _unitOfWork = unitOfWork;
    }

    public async Task<CampaignRunResult> RunAsync(CancellationToken cancellationToken)
    {
        var result = new CampaignRunResult
        {
            ClosedCampaigns = await CloseEndedCampaignsAsync(cancellationToken)
        };

        var payable = new List<PendingRewardPayout>();
        foreach (var trigger in _triggers.All)
        {
            payable.AddRange(await _pipeline.RunAsync(trigger, result, cancellationToken));
        }

        result.GrantedRedemptions = await _payer.PayAsync(payable, cancellationToken);
        result.PendingRedemptions = await _unitOfWork.RewardRedemptionRepository.Query
            .CountAsync(r => r.Status == RewardRedemptionStatus.Pending, cancellationToken);
        return result;
    }

    // Marks Ended every Active or Paused campaign whose end has passed -- recorded as ending AT its
    // end, so nothing after it ever matches. One transaction per campaign; returns how many closed.
    private async Task<int> CloseEndedCampaignsAsync(CancellationToken cancellationToken)
    {
        var ended = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .EndedBy(DateTime.UtcNow)
            .Select(c => new { c.Id, c.Status, EndsAt = c.EndsAt.Value })
            .ToListAsync(cancellationToken);

        var closed = 0;
        foreach (var campaign in ended)
        {
            var moved = await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                if (!await uow.CampaignRepository.TryChangeStatusAsync(campaign.Id, campaign.Status, null, CampaignStatus.Ended, campaign.EndsAt, ct))
                {
                    return false;
                }

                await uow.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
            if (moved)
            {
                closed++;
            }
        }

        return closed;
    }
}
