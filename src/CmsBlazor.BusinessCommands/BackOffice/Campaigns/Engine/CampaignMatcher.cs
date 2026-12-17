using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// One campaign an event fired, and the rule that fired it.
public sealed record CampaignFiring(CampaignEntity Campaign, CampaignRuleEntity Rule);

// Which campaigns one trigger event fires, and by which rule. Pure -- no database, no clock -- and
// the same for every trigger:
//   - a campaign counts only if its STATUS HISTORY says it was Active when the event happened, and
//     the event is within its StartsAt/EndsAt -- never its current Status, so nothing during a pause
//     or before activation counts, however late it's evaluated;
//   - per campaign, its FIRST rule by priority reacting to the event's trigger whose conditions all
//     hold fires. Campaigns are independent -- their rewards stack.
public static class CampaignMatcher
{
    // `campaigns` must carry their status histories, rules and conditions.
    public static IReadOnlyList<CampaignFiring> Match(
        CampaignTriggerType trigger,
        DateTime occurredAt,
        CampaignFacts facts,
        IEnumerable<CampaignEntity> campaigns)
    {
        var at = occurredAt.AsUtc();
        return campaigns
            .Where(c => c.StatusHistories.StatusAt(at) == CampaignStatus.Active
                && c.StartsAt <= at
                && (c.EndsAt == null || at < c.EndsAt))
            .Select(c => new CampaignFiring(c, FirstMatchingRule(c, trigger, facts)))
            .Where(f => f.Rule != null)
            .ToList();
    }

    // The status a campaign had at `at`, from its history (null before it existed). Same-instant rows
    // resolve to the one written last.
    private static CampaignStatus? StatusAt(this IEnumerable<CampaignStatusHistoryEntity> history, DateTime at)
        => history
            .Where(h => h.ChangedAt <= at)
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.CreatedDate)
            .Select(h => (CampaignStatus?)h.Status)
            .FirstOrDefault();

    private static CampaignRuleEntity FirstMatchingRule(CampaignEntity campaign, CampaignTriggerType trigger, CampaignFacts facts)
        => campaign.Rules
            .Where(r => r.TriggerType == trigger)
            .OrderBy(r => r.Priority)
            .FirstOrDefault(r => CampaignConditionEvaluator.AllHold(
                r.Conditions.Select(x => new CampaignCondition(x.Field, x.Operator, CampaignConditionCatalogue.Deserialize(x.Value))),
                facts));
}
