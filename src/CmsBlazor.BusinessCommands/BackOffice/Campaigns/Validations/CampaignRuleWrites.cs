using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Requests;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Database.Cms.Entities;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Validations;

// What writing a rule shares: the refusals its validators answer with, and the rows its handlers
// store -- built from a request whose annotations passed (SaveCampaignRuleRequest.Validate), so the
// trigger is registered and every condition normalises.
internal static class CampaignRuleWrites
{
    public const string LockedMessage = "Rules are locked once a campaign has been activated -- clone it to change them.";

    public static string PriorityTaken(int priority) => $"Another rule of this campaign already has priority {priority}.";

    // Normalised against the trigger's definition: canonical role names, lower-case domains,
    // round-trip UTC dates, duplicates dropped.
    public static List<CampaignRuleConditionEntity> ToConditionEntities(this SaveCampaignRuleRequest request, CampaignTriggerRegistry triggers)
    {
        var trigger = triggers.Find(request.TriggerType).Definition;
        return (request.Conditions ?? [])
            .Select(condition =>
            {
                CampaignConditionCatalogue.TryNormalize(trigger, condition.Field, condition.Operator, condition.Values, out var values);
                return new CampaignRuleConditionEntity
                {
                    Field = condition.Field,
                    Operator = condition.Operator,
                    Value = CampaignConditionCatalogue.Serialize(values)
                };
            })
            .ToList();
    }

    public static List<CampaignRewardEventEntity> ToRewardEventEntities(this SaveCampaignRuleRequest request)
        => request.RewardEvents
            .Select(e => new CampaignRewardEventEntity
            {
                Name = e.Name.Trim(),
                RewardType = e.RewardType,
                Points = e.Points,
                OncePerConsumer = e.OncePerConsumer
            })
            .ToList();
}
