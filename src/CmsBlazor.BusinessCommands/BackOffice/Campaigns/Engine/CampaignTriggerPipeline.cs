using CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// Everything the engine does for ONE trigger, in three stages -- the only place work is done trigger
// by trigger:
//   1. discover -- while an Active campaign reacts to it, from the earliest one's start, the trigger
//      records what happened (ICampaignTrigger.DiscoverAsync);
//   2. evaluate -- its Pending events, in batches: facts from the trigger (BuildFactsAsync), which
//      campaigns they fire (CampaignMatcher), what that earns (RewardIssuer);
//   3. check payouts -- the Pending redemptions its events earned: the trigger declines what can no
//      longer be paid (CheckPayoutsAsync), the rest are returned for the engine to pay.
// Each stage is isolated: one that throws is logged, the next still runs, this trigger's leftovers
// wait for the next run -- and other triggers never notice.
public sealed class CampaignTriggerPipeline
{
    private const int MaxBatchesPerRun = 20;
    private const int EvaluationBatchSize = 100;
    private const int PayoutCheckLimit = 2_000;

    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly RewardIssuer _issuer;
    private readonly RewardPayer _payer;
    private readonly ILogger<CampaignTriggerPipeline> _logger;

    public CampaignTriggerPipeline(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        RewardIssuer issuer,
        RewardPayer payer,
        ILogger<CampaignTriggerPipeline> logger)
    {
        _unitOfWork = unitOfWork;
        _issuer = issuer;
        _payer = payer;
        _logger = logger;
    }

    // Runs the three stages for `trigger`, counting into `result` as it goes (so a stage that fails
    // part-way still counts what it did). Returns the payouts cleared to pay.
    public async Task<IReadOnlyList<PendingRewardPayout>> RunAsync(
        ICampaignTrigger trigger,
        CampaignRunResult result,
        CancellationToken cancellationToken)
    {
        await IsolateAsync(trigger, "discovery", () => DiscoverAsync(trigger, result, cancellationToken));
        await IsolateAsync(trigger, "evaluation", () => EvaluateAsync(trigger, result, cancellationToken));

        IReadOnlyList<PendingRewardPayout> payable = [];
        await IsolateAsync(trigger, "payout checks", async () => payable = await CheckPayoutsAsync(trigger, cancellationToken));
        return payable;
    }

    private async Task IsolateAsync(ICampaignTrigger trigger, string stage, Func<Task> run)
    {
        try
        {
            await run();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Campaign trigger {Trigger}: {Stage} failed; retrying next run.", trigger.Definition.Trigger, stage);
        }
    }

    // ── 1. Discover ──────────────────────────────────────────────────────────

    private async Task DiscoverAsync(ICampaignTrigger trigger, CampaignRunResult result, CancellationToken cancellationToken)
    {
        var earliestStart = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .ActiveReactingTo(trigger.Definition.Trigger)
            .Select(c => (DateTime?)c.StartsAt)
            .MinAsync(cancellationToken);
        if (earliestStart is not { } start)
        {
            return;
        }

        for (var batch = 0; batch < MaxBatchesPerRun; batch++)
        {
            var (recorded, more) = await trigger.DiscoverAsync(start.AsUtc(), cancellationToken);
            result.DiscoveredEvents += recorded;
            if (!more)
            {
                break;
            }
        }
    }

    // ── 2. Evaluate ──────────────────────────────────────────────────────────

    private async Task EvaluateAsync(ICampaignTrigger trigger, CampaignRunResult result, CancellationToken cancellationToken)
    {
        for (var batch = 0; batch < MaxBatchesPerRun; batch++)
        {
            if (await EvaluateBatchAsync(trigger, result, cancellationToken) < EvaluationBatchSize)
            {
                break;
            }
        }
    }

    // One batch of the trigger's Pending events, oldest first, each issued in its own transaction.
    // Returns how many this run claimed.
    private async Task<int> EvaluateBatchAsync(ICampaignTrigger trigger, CampaignRunResult result, CancellationToken cancellationToken)
    {
        var type = trigger.Definition.Trigger;
        var events = await _unitOfWork.CampaignTriggerEventRepository.Query
            .AsNoTracking()
            .PendingOf(type)
            .Take(EvaluationBatchSize)
            .ToListAsync(cancellationToken);
        if (events.Count == 0)
        {
            return 0;
        }

        var facts = await trigger.BuildFactsAsync(events, cancellationToken);
        var campaigns = await _unitOfWork.CampaignRepository.Query
            .AsNoTracking()
            .MatchableFor(type, events.Min(e => e.OccurredAt), events.Max(e => e.OccurredAt))
            .ToListAsync(cancellationToken);

        var claimed = 0;
        foreach (var triggerEvent in events)
        {
            // No facts: the event can't qualify (its consumer's account is gone) -- claimed, firing nothing.
            var eventFacts = facts.GetValueOrDefault(triggerEvent.Id);
            IReadOnlyList<CampaignFiring> fired = eventFacts == null
                ? []
                : CampaignMatcher.Match(type, triggerEvent.OccurredAt, eventFacts, campaigns);

            var outcome = await _issuer.IssueAsync(triggerEvent, eventFacts, fired, cancellationToken);
            if (outcome.Claimed)
            {
                claimed++;
                result.EvaluatedEvents++;
                result.IssuedRedemptions += outcome.Issued;
                result.DeclinedRedemptions += outcome.Declined;
            }
        }

        return claimed;
    }

    // ── 3. Check payouts ─────────────────────────────────────────────────────

    // One bounded pass, oldest first: what the trigger says can't be paid is declined for good; the
    // rest is returned to pay. (Redemptions earned by a trigger with no implementation registered
    // wait, Pending, untouched.)
    private async Task<IReadOnlyList<PendingRewardPayout>> CheckPayoutsAsync(ICampaignTrigger trigger, CancellationToken cancellationToken)
    {
        var pending = await _unitOfWork.RewardRedemptionRepository.Query
            .AsNoTracking()
            .PendingPayoutsOf(trigger.Definition.Trigger)
            .Take(PayoutCheckLimit)
            .ToPendingRewardPayouts()
            .ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return [];
        }

        var declines = await trigger.CheckPayoutsAsync(pending, cancellationToken);
        foreach (var payout in pending)
        {
            if (declines.TryGetValue(payout.Id, out var reason))
            {
                await _payer.DeclineAsync(payout, reason, cancellationToken);
            }
        }

        return [.. pending.Where(p => !declines.ContainsKey(p.Id))];
    }
}
