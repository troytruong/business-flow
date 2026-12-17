using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.BackOfficeIdentity.Entities;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.DataExecutionQueries.UnitOfWorks.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;

// One thing that happened, as a discovered trigger reads it -- recorded as a trigger event.
public sealed record CampaignTriggerSource(
    CampaignTriggerSourceType SourceType,
    Guid SourceId,
    Guid ConsumerId,
    string ConsumerEmail,
    string ConsumerFullName,
    DateTime OccurredAt);

// A trigger found by reading what happened since its cursor (CampaignTriggerCursors, one row per
// trigger) -- for what happens somewhere the campaign engine can't hook into, such as another
// database. The cursor, the overlap and recording the events are here; a trigger only says how to
// read its sources (ReadSourcesAsync).
//
// Re-reads DiscoveryOverlap behind its cursor, so a row committed just after a read is never
// missed; the trigger events' unique (TriggerType, SourceId) index makes re-reading harmless, and a
// race with another run rolls the batch back to be re-read next time.
public abstract class DiscoveredCampaignTriggerBase : CampaignTriggerBase
{
    private static readonly TimeSpan DiscoveryOverlap = TimeSpan.FromMinutes(5);
    private const int DiscoveryBatchSize = 500;

    private readonly ICmsUnitOfWork<BackOfficeIdentityEntity> _unitOfWork;
    private readonly ILogger _logger;

    protected DiscoveredCampaignTriggerBase(
        ICmsUnitOfWork<BackOfficeIdentityEntity> unitOfWork,
        IConsumerUnitOfWork<BackOfficeIdentityEntity> consumerUnitOfWork,
        ILogger logger)
        : base(consumerUnitOfWork)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    // What happened in [from, to], oldest first by OccurredAt, at most `take` of them.
    protected abstract Task<IReadOnlyList<CampaignTriggerSource>> ReadSourcesAsync(
        DateTime from,
        DateTime to,
        int take,
        CancellationToken cancellationToken);

    public sealed override async Task<(int Recorded, bool More)> DiscoverAsync(DateTime notBefore, CancellationToken cancellationToken)
    {
        var trigger = Definition.Trigger;
        var cursor = await _unitOfWork.CampaignTriggerCursorRepository.Query
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.TriggerType == trigger, cancellationToken);
        var readFrom = cursor == null || cursor.DiscoveredUntil - DiscoveryOverlap < notBefore
            ? notBefore
            : cursor.DiscoveredUntil - DiscoveryOverlap;
        var readAt = DateTime.UtcNow;

        var sources = await ReadSourcesAsync(readFrom, readAt, DiscoveryBatchSize, cancellationToken);

        var more = sources.Count == DiscoveryBatchSize;
        // A full batch continues from its last row next time; otherwise everything up to the read is done.
        var discoveredUntil = more ? sources[^1].OccurredAt.AsUtc() : readAt;

        try
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async (uow, ct) =>
            {
                var ids = sources.Select(s => s.SourceId).ToList();
                var known = await uow.CampaignTriggerEventRepository.Query
                    .Where(e => e.TriggerType == trigger && ids.Contains(e.SourceId))
                    .Select(e => e.SourceId)
                    .ToListAsync(ct);

                var recorded = 0;
                foreach (var source in sources.Where(s => !known.Contains(s.SourceId)))
                {
                    await uow.CampaignTriggerEventRepository.AddAsync(new CampaignTriggerEventEntity
                    {
                        TriggerType = trigger,
                        SourceType = source.SourceType,
                        SourceId = source.SourceId,
                        ConsumerId = source.ConsumerId,
                        ConsumerEmail = CampaignFacts.NormalizeEmail(source.ConsumerEmail),
                        ConsumerFullName = source.ConsumerFullName ?? string.Empty,
                        OccurredAt = source.OccurredAt.AsUtc(),
                        Status = CampaignTriggerEventStatus.Pending
                    });
                    recorded++;
                }

                var tracked = await uow.CampaignTriggerCursorRepository.Query
                    .FirstOrDefaultAsync(c => c.TriggerType == trigger, ct);
                if (tracked == null)
                {
                    await uow.CampaignTriggerCursorRepository.AddAsync(new CampaignTriggerCursorEntity
                    {
                        TriggerType = trigger,
                        DiscoveredUntil = discoveredUntil
                    });
                }
                else if (discoveredUntil > tracked.DiscoveredUntil)
                {
                    tracked.DiscoveredUntil = discoveredUntil;
                }

                await uow.SaveChangesAsync(ct);
                return (recorded, more);
            }, cancellationToken);
        }
        catch (Exception ex) when (ex.Has<DbUpdateException>())
        {
            // Another run recorded some of these first -- the unique index stopped a duplicate and
            // this whole batch rolled back. The next run re-reads them and skips what's known.
            _logger.LogWarning(ex, "Campaign discovery of {Trigger} raced another run; retrying next time.", trigger);
            return (0, false);
        }
    }
}
