using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;
using Microsoft.EntityFrameworkCore;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.QueryExtensions;

// The queries the campaign engine runs (CampaignEngine, CampaignTriggerPipeline) -- built here,
// executed there.
public static class CampaignEngineQueryExtensions
{
    // Active or Paused campaigns whose end has passed by `now` -- to be closed.
    public static IQueryable<CampaignEntity> EndedBy(this IQueryable<CampaignEntity> campaigns, DateTime now)
        => campaigns.Where(c => (c.Status == CampaignStatus.Active || c.Status == CampaignStatus.Paused)
            && c.EndsAt != null && c.EndsAt <= now);

    // Active campaigns with a rule reacting to `trigger` -- while there's one, the trigger discovers
    // its events, from the earliest one's start.
    public static IQueryable<CampaignEntity> ActiveReactingTo(this IQueryable<CampaignEntity> campaigns, CampaignTriggerType trigger)
        => campaigns.Where(c => c.Status == CampaignStatus.Active && c.Rules.Any(r => r.TriggerType == trigger));

    // `trigger`'s Pending events, oldest first.
    public static IQueryable<CampaignTriggerEventEntity> PendingOf(this IQueryable<CampaignTriggerEventEntity> events, CampaignTriggerType trigger)
        => events
            .Where(e => e.Status == CampaignTriggerEventStatus.Pending && e.TriggerType == trigger)
            .OrderBy(e => e.OccurredAt);

    // Every campaign with a rule reacting to `trigger` that could have been Active at some moment in
    // [earliest, latest], with what CampaignMatcher reads -- status history, rules, conditions -- and
    // the rules' reward events, which RewardIssuer issues.
    public static IQueryable<CampaignEntity> MatchableFor(
        this IQueryable<CampaignEntity> campaigns,
        CampaignTriggerType trigger,
        DateTime earliest,
        DateTime latest)
        => campaigns
            .Include(c => c.StatusHistories)
            .Include(c => c.Rules).ThenInclude(r => r.Conditions)
            .Include(c => c.Rules).ThenInclude(r => r.RewardEvents)
            .AsSplitQuery()
            .Where(c => c.Status != CampaignStatus.Draft
                && c.StartsAt <= latest
                && (c.EndsAt == null || c.EndsAt > earliest)
                && c.Rules.Any(r => r.TriggerType == trigger));

    // Pending redemptions earned by `trigger`'s events, oldest first -- of campaigns that aren't
    // paused (an Ended campaign still pays what it promised).
    public static IQueryable<RewardRedemptionEntity> PendingPayoutsOf(this IQueryable<RewardRedemptionEntity> redemptions, CampaignTriggerType trigger)
        => redemptions
            .Where(r => r.Status == RewardRedemptionStatus.Pending
                && r.TriggerEvent.TriggerType == trigger
                && (r.Campaign.Status == CampaignStatus.Active || r.Campaign.Status == CampaignStatus.Ended))
            .OrderBy(r => r.IssuedAt);

    // What paying a redemption needs (and its trigger checks first).
    public static IQueryable<PendingRewardPayout> ToPendingRewardPayouts(this IQueryable<RewardRedemptionEntity> redemptions)
        => redemptions.Select(r => new PendingRewardPayout(
            r.Id, r.CampaignId, r.TriggerEventId, r.TriggerEvent.SourceId, r.ConsumerId, r.ConsumerFullName, r.Points,
            r.Campaign.Name, r.Campaign.CurrencyCode, r.Campaign.FunderId, r.Campaign.FunderFullName,
            r.RewardEvent.Name, r.IssuedAt));
}
