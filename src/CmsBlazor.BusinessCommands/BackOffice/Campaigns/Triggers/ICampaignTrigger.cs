using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.Database.Cms.Entities;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;

// What a rule reacting to one trigger may test: the trigger, its name in the rule editor, and the
// condition fields it offers (each defined once in CampaignConditionCatalogue).
public sealed record CampaignTriggerDefinition(
    CampaignTriggerType Trigger,
    string Name,
    IReadOnlyList<CampaignConditionField> Fields);

// Everything that differs between CampaignTriggerTypes, behind one contract -- one implementation
// per trigger, found through CampaignTriggerRegistry: how its events are found, what facts its
// conditions read, and whether a redemption it earned can still be paid. The engine stays
// trigger-agnostic: matching, the limit, once-per-consumer and moving the money (a Reward
// transaction) are the same whatever the trigger, so a new trigger is a new class (and its
// registration), never a change to the engine.
//
// Derive from CampaignTriggerBase (recorded where it happens) or DiscoveredCampaignTriggerBase
// (found by reading what happened since a cursor), not from this interface directly.
public interface ICampaignTrigger
{
    CampaignTriggerDefinition Definition { get; }

    // Records one batch of trigger events that happened since this trigger's cursor -- never before
    // `notBefore`, the earliest start of an Active campaign reacting to it (the engine only calls
    // this while one exists). `More` is true when another batch is waiting.
    Task<(int Recorded, bool More)> DiscoverAsync(DateTime notBefore, CancellationToken cancellationToken);

    // The facts conditions read about each of these events (all of this trigger), keyed by event
    // id. An event missing from the result can't qualify -- its consumer's account is gone.
    Task<IReadOnlyDictionary<Guid, CampaignFacts>> BuildFactsAsync(
        IReadOnlyList<CampaignTriggerEventEntity> events,
        CancellationToken cancellationToken);

    // Checked just before paying these Pending redemptions (all earned by this trigger's events):
    // the ones that can no longer be paid, by redemption id, with why -- the engine declines them
    // for good (giving their slots back to the campaign's limit). Every other one is paid.
    Task<IReadOnlyDictionary<Guid, string>> CheckPayoutsAsync(
        IReadOnlyList<PendingRewardPayout> payouts,
        CancellationToken cancellationToken);
}
