using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;

// Every registered ICampaignTrigger, by the CampaignTriggerType it handles -- what the engine runs,
// what a rule may react to (saving one for a trigger with no implementation is a 400) and what the
// rule editor offers. A CampaignTriggerType member with no implementation registered simply isn't
// available yet; two implementations of one type is a startup error.
public sealed class CampaignTriggerRegistry
{
    private readonly SortedDictionary<CampaignTriggerType, ICampaignTrigger> _triggers = [];

    public CampaignTriggerRegistry(IEnumerable<ICampaignTrigger> triggers)
    {
        foreach (var trigger in triggers)
        {
            if (!_triggers.TryAdd(trigger.Definition.Trigger, trigger))
            {
                throw new InvalidOperationException($"More than one campaign trigger handles {trigger.Definition.Trigger}.");
            }
        }
    }

    public IReadOnlyCollection<ICampaignTrigger> All => _triggers.Values;

    public IReadOnlyList<CampaignTriggerDefinition> Definitions => [.. _triggers.Values.Select(t => t.Definition)];

    // Null when nothing handles it.
    public ICampaignTrigger Find(CampaignTriggerType trigger) => _triggers.GetValueOrDefault(trigger);
}
