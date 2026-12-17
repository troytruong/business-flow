using System.ComponentModel.DataAnnotations;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Core.Attributes.Validations;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Requests;

// A new Draft campaign. Its funder is the caller -- the admin whose budget pays its redemptions.
public class CreateCampaignRequest : IValidatableObject
{
    // Stored upper-cased, unique, never changes.
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(2048)]
    public string Description { get; set; } = string.Empty;

    // The real currency the funder's budget pays in -- the Credit product must be priced in it.
    [RequiredText(ErrorMessage = "Choose the currency the campaign pays in.")]
    public string CurrencyCode { get; set; } = string.Empty;

    // UTC. Only events at or after StartsAt, and before EndsAt (null = until it's ended), count.
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }

    // Null = no limit.
    [Range(1, int.MaxValue, ErrorMessage = CampaignDates.LimitMessage)]
    public int? MaxRedemptions { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        => CampaignDates.Validate(StartsAt, EndsAt);
}

// A Draft can change everything but its code. Once Active or Paused, only the name, description, end
// and limit can -- consumers qualify on the rest. An Ended campaign doesn't change.
public class UpdateCampaignRequest : IValidatableObject
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    [OptionalText(2048)]
    public string Description { get; set; } = string.Empty;

    [RequiredText(ErrorMessage = "Choose the currency the campaign pays in.")]
    public string CurrencyCode { get; set; } = string.Empty;

    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = CampaignDates.LimitMessage)]
    public int? MaxRedemptions { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        => CampaignDates.Validate(StartsAt, EndsAt);
}

// A rule, saved WHOLE: its trigger, priority, conditions and reward events together (Drafts only).
public class SaveCampaignRuleRequest : IValidatableObject
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    public CampaignTriggerType TriggerType { get; set; }

    // Unique within the campaign; lower is tried first.
    [Range(1, int.MaxValue, ErrorMessage = "Priority must be 1 or more (lower is tried first).")]
    public int Priority { get; set; }

    // All must hold. None = matches every event of the trigger.
    public List<CampaignRuleConditionRequest> Conditions { get; set; } = [];

    // At least one: what the consumer gets when the rule fires.
    [NotEmptyList("A rule needs at least one reward event -- what the consumer gets.")]
    public List<CampaignRewardEventRequest> RewardEvents { get; set; } = [];

    // A rule may react only to a trigger that has an implementation registered (CampaignTriggerRegistry),
    // and test only the fields it offers (CampaignConditionCatalogue); its reward events are named apart.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var triggers = (CampaignTriggerRegistry)validationContext.GetService(typeof(CampaignTriggerRegistry))
            ?? throw new InvalidOperationException($"{nameof(CampaignTriggerRegistry)} isn't registered.");
        var trigger = triggers.Find(TriggerType);
        if (trigger == null)
        {
            yield return new ValidationResult($"Rules can't react to {TriggerType} yet.", [nameof(TriggerType)]);
            yield break;
        }

        foreach (var condition in Conditions ?? [])
        {
            var error = CampaignConditionCatalogue.TryNormalize(trigger.Definition, condition.Field, condition.Operator, condition.Values, out _);
            if (error != null)
            {
                yield return new ValidationResult(error, [nameof(Conditions)]);
                yield break;
            }
        }

        var names = (RewardEvents ?? []).Select(e => e.Name.Trim()).ToList();
        if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Count)
        {
            yield return new ValidationResult("Give each of a rule's reward events its own name.", [nameof(RewardEvents)]);
        }
    }
}

public class CampaignRuleConditionRequest
{
    public CampaignConditionField Field { get; set; }
    public CampaignConditionOperator Operator { get; set; }

    // One value, or one or more for "is any of"/"is none of" -- see GET /api/campaigns/v1/catalogue.
    public List<string> Values { get; set; } = [];
}

public class CampaignRewardEventRequest : IValidatableObject
{
    [RequiredText(256)]
    public string Name { get; set; } = string.Empty;

    public RewardType RewardType { get; set; } = RewardType.GrantCredits;

    // Whole credits.
    public decimal Points { get; set; }

    // True: at most once per consumer and per email address, ever. False: every time the rule fires.
    public bool OncePerConsumer { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RewardType != RewardType.GrantCredits)
        {
            yield return new ValidationResult($"Reward type {RewardType} isn't supported.", [nameof(RewardType)]);
        }

        if (Points <= 0 || Points != decimal.Truncate(Points))
        {
            yield return new ValidationResult($"\"{Name.Trim()}\" must grant a whole number of credits greater than zero.", [nameof(Points)]);
        }
    }
}

// Copies any campaign -- with its rules -- into a new Draft funded by the caller.
public class CloneCampaignRequest
{
    [Code(64)]
    public string Code { get; set; } = string.Empty;

    // Null keeps the original's name.
    [OptionalText(256, NotBlank = true)]
    public string Name { get; set; }
}

// The checks on a campaign's own dates, shared by create and update.
internal static class CampaignDates
{
    public const string LimitMessage = "The redemption limit must be greater than zero, or empty for none.";

    public static IEnumerable<ValidationResult> Validate(DateTime startsAt, DateTime? endsAt)
    {
        if (startsAt == default)
        {
            yield return new ValidationResult("Choose when the campaign starts.", [nameof(CreateCampaignRequest.StartsAt)]);
        }
        else if (endsAt is { } ends && ends <= startsAt)
        {
            yield return new ValidationResult("The campaign must end after it starts.", [nameof(CreateCampaignRequest.EndsAt)]);
        }
    }
}
