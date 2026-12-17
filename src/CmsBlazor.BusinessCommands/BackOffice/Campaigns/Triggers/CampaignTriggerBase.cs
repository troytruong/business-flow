using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;

// What every trigger shares: every event is something a consumer did, so the consumer facts
// (ConsumerRole, EmailDomain) and OccurredAt are read here, once, from the consumer's CURRENT
// account in cms_consumer -- a deleted account is filtered out, so its events can't qualify. A
// trigger adds its own facts in AddFactsAsync.
//
// Likewise a redemption is never paid to a consumer whose account is gone; a trigger adds its own
// reasons not to pay (say, the purchase it rewards was refunded) in AddPayoutChecksAsync.
//
// Discovery does nothing by default: a trigger whose event is recorded where it happens (by the
// handler that does it, in the same transaction) has nothing to find. One found by reading what
// happened since a cursor derives DiscoveredCampaignTriggerBase instead.
public abstract class CampaignTriggerBase : ICampaignTrigger
{
    private const string ConsumerGoneReason = "The consumer's account no longer exists.";

    protected CampaignTriggerBase(IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork)
    {
        ConsumerUnitOfWork = consumerUnitOfWork;
    }

    protected IConsumerUnitOfWork<BackOfficeIdentityEntity> ConsumerUnitOfWork { get; }

    public abstract CampaignTriggerDefinition Definition { get; }

    public virtual Task<(int Recorded, bool More)> DiscoverAsync(DateTime notBefore, CancellationToken cancellationToken)
        => Task.FromResult((0, false));

    public async Task<IReadOnlyDictionary<Guid, CampaignFacts>> BuildFactsAsync(
        IReadOnlyList<CampaignTriggerEventEntity> events,
        CancellationToken cancellationToken)
    {
        var consumerIds = events.Select(e => e.ConsumerId).Distinct().ToList();
        var consumers = await ConsumerUnitOfWork.ConsumerRepository.Query
            .AsNoTracking()
            .Where(c => consumerIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Email, Role = c.Roles.Select(r => r.Name).FirstOrDefault() })
            .ToDictionaryAsync(c => c.Id, cancellationToken);

        var facts = new Dictionary<Guid, CampaignFacts>();
        foreach (var triggerEvent in events)
        {
            if (!consumers.TryGetValue(triggerEvent.ConsumerId, out var consumer))
            {
                continue;
            }

            facts[triggerEvent.Id] = new CampaignFacts()
                .Set(CampaignConditionField.ConsumerRole, consumer.Role)
                .Set(CampaignConditionField.EmailDomain, CampaignFacts.DomainOf(consumer.Email ?? triggerEvent.ConsumerEmail))
                .Set(CampaignConditionField.OccurredAt, triggerEvent.OccurredAt);
        }

        await AddFactsAsync(events, facts, cancellationToken);
        return facts;
    }

    // A trigger's own facts, added to what's already there for each event that can qualify (only
    // the events present in `facts`). Batch the reads -- one query for all of `events`.
    protected virtual Task AddFactsAsync(
        IReadOnlyList<CampaignTriggerEventEntity> events,
        IReadOnlyDictionary<Guid, CampaignFacts> facts,
        CancellationToken cancellationToken)
        => Task.CompletedTask;

    public async Task<IReadOnlyDictionary<Guid, string>> CheckPayoutsAsync(
        IReadOnlyList<PendingRewardPayout> payouts,
        CancellationToken cancellationToken)
    {
        var consumerIds = payouts.Select(p => p.ConsumerId).Distinct().ToList();
        var existing = (await ConsumerUnitOfWork.ConsumerRepository.Query
            .AsNoTracking()
            .Where(c => consumerIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken)).ToHashSet();

        var declines = payouts
            .Where(p => !existing.Contains(p.ConsumerId))
            .ToDictionary(p => p.Id, _ => ConsumerGoneReason);

        await AddPayoutChecksAsync([.. payouts.Where(p => !declines.ContainsKey(p.Id))], declines, cancellationToken);
        return declines;
    }

    // A trigger's own reasons not to pay, added to `declines` (redemption id -> reason) for any of
    // `payouts` -- those still payable after the shared checks. Batch the reads, as for facts. A
    // decline is final: decline only what can never become payable again.
    protected virtual Task AddPayoutChecksAsync(
        IReadOnlyList<PendingRewardPayout> payouts,
        IDictionary<Guid, string> declines,
        CancellationToken cancellationToken)
        => Task.CompletedTask;
}
