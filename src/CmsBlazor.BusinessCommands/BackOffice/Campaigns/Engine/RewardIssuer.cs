using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// What issuing one trigger event did. Claimed is false when another run had already claimed it, or
// a race rolled this one back (it's Pending again, retried next run).
public sealed record RewardIssueOutcome(bool Claimed, int Issued, int Declined);

// Issues what ONE trigger event earned, in one transaction -- the same for every trigger:
//   - claims the event (Pending -> Evaluated, snapshotting its facts) -- of two runs, one gets past it;
//   - per campaign it fired, one redemption per reward event of the firing rule, skipping a
//     once-per-consumer one this consumer (or this email) already has;
//   - the limit is all-or-nothing per firing: within it they're Pending, otherwise all Declined.
// Who earns is the event's consumer, as its trigger recorded them.
public sealed class RewardIssuer
{
    private const string LimitReachedReason = "The campaign's redemption limit was reached.";

    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger<RewardIssuer> _logger;

    public RewardIssuer(ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork, ILogger<RewardIssuer> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // The order a rule's reward events are issued (and listed) in: as they were saved.
    public static IEnumerable<CampaignRewardEventEntity> InIssueOrder(IEnumerable<CampaignRewardEventEntity> rewardEvents)
        => rewardEvents.OrderBy(e => e.CreatedDate).ThenBy(e => e.Name);

    // `facts` is null for an event that can't qualify (its consumer's account is gone) -- it's
    // claimed, and `fired` is empty.
    public async Task<RewardIssueOutcome> IssueAsync(
        CampaignTriggerEventEntity triggerEvent,
        CampaignFacts facts,
        IReadOnlyList<CampaignFiring> fired,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var now = DateTime.UtcNow;
                var factsJson = facts?.ToJson();

                // The claim: of two evaluations of one event, only one gets past this.
                var claimed = await uow.CampaignTriggerEventRepository.Query
                    .Where(e => e.Id == triggerEvent.Id && e.Status == CampaignTriggerEventStatus.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(e => e.Status, CampaignTriggerEventStatus.Evaluated)
                        .SetProperty(e => e.EvaluatedAt, now)
                        .SetProperty(e => e.Facts, factsJson)
                        .SetProperty(e => e.ModifiedDate, now), ct);
                if (claimed == 0)
                {
                    return new RewardIssueOutcome(false, 0, 0);
                }

                int issued = 0, declined = 0;
                // Who earns it, as the trigger recorded them.
                var consumerId = triggerEvent.ConsumerId;
                var email = CampaignFacts.NormalizeEmail(triggerEvent.ConsumerEmail);
                foreach (var (campaign, rule) in fired)
                {
                    // One redemption per reward event -- skipping a once-per-consumer one this
                    // consumer (or this email) already has.
                    var toIssue = new List<CampaignRewardEventEntity>();
                    foreach (var rewardEvent in InIssueOrder(rule.RewardEvents))
                    {
                        var already = rewardEvent.OncePerConsumer && await uow.RewardRedemptionRepository.Query
                            .AnyAsync(r => r.RewardEventId == rewardEvent.Id
                                && (r.OncePerConsumerId == consumerId || r.OncePerConsumerEmail == email), ct);
                        if (!already)
                        {
                            toIssue.Add(rewardEvent);
                        }
                    }

                    if (toIssue.Count == 0)
                    {
                        continue;
                    }

                    // The limit's gate: a rule firing takes all of its redemptions or none.
                    var count = toIssue.Count;
                    var withinLimit = await uow.CampaignRepository.Query
                        .Where(c => c.Id == campaign.Id && (c.MaxRedemptions == null || c.IssuedRedemptions + count <= c.MaxRedemptions))
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(c => c.IssuedRedemptions, c => c.IssuedRedemptions + count)
                            .SetProperty(c => c.ModifiedDate, now), ct) > 0;

                    foreach (var rewardEvent in toIssue)
                    {
                        await uow.RewardRedemptionRepository.AddAsync(new RewardRedemptionEntity
                        {
                            CampaignId = campaign.Id,
                            RuleId = rule.Id,
                            RewardEventId = rewardEvent.Id,
                            TriggerEventId = triggerEvent.Id,
                            ConsumerId = consumerId,
                            ConsumerEmail = email,
                            ConsumerFullName = triggerEvent.ConsumerFullName ?? string.Empty,
                            Points = rewardEvent.Points,
                            Status = withinLimit ? RewardRedemptionStatus.Pending : RewardRedemptionStatus.Declined,
                            DeclineReason = withinLimit ? null : LimitReachedReason,
                            OncePerConsumerId = rewardEvent.OncePerConsumer ? consumerId : null,
                            OncePerConsumerEmail = rewardEvent.OncePerConsumer ? email : null,
                            IssuedAt = now
                        });
                    }

                    if (withinLimit)
                    {
                        issued += count;
                    }
                    else
                    {
                        declined += count;
                    }
                }

                await uow.SaveChangesAsync(ct);
                return new RewardIssueOutcome(true, issued, declined);
            }, cancellationToken);
        }
        catch (Exception ex) when (ex.Has<DbUpdateException>())
        {
            // A once-per-consumer redemption raced another evaluation; this one rolled back (the
            // event is Pending again) and the next run's pre-check skips what was issued.
            _logger.LogWarning(ex, "Evaluating campaign trigger event {TriggerEventId} raced another run; retrying next time.", triggerEvent.Id);
            return new RewardIssueOutcome(false, 0, 0);
        }
    }
}
