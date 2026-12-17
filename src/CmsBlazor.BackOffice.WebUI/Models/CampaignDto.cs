namespace CmsBlazor.BackOffice.WebUI.Models;

// Mirrors CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs -- a campaign with its
// rules (each with its conditions and reward events) and where it stands.
public sealed class CampaignDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid FunderId { get; set; }
    public string FunderFullName { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? MaxRedemptions { get; set; }
    public int IssuedRedemptions { get; set; }
    // Draft, Active, Paused or Ended.
    public string Status { get; set; } = string.Empty;
    public List<CampaignRuleDto> Rules { get; set; } = [];
    public CampaignTotalsDto Totals { get; set; } = new();
    public DateTime CreatedDate { get; set; }
}

public sealed class CampaignRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TriggerType { get; set; } = string.Empty;
    public int Priority { get; set; }
    public List<CampaignConditionDto> Conditions { get; set; } = [];
    public List<CampaignRewardEventDto> RewardEvents { get; set; } = [];
}

public sealed class CampaignConditionDto
{
    public Guid Id { get; set; }
    public string Field { get; set; } = string.Empty;
    public string Operator { get; set; } = string.Empty;
    public List<string> Values { get; set; } = [];
}

public sealed class CampaignRewardEventDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RewardType { get; set; } = "GrantCredits";
    public decimal Points { get; set; }
    public bool OncePerConsumer { get; set; } = true;
}

public sealed class CampaignTotalsDto
{
    public int Pending { get; set; }
    public int Granted { get; set; }
    public int Declined { get; set; }
    public int Cancelled { get; set; }
    public decimal PendingPoints { get; set; }
    public decimal GrantedPoints { get; set; }
    public decimal AmountSpent { get; set; }
    // Null while the Credit product isn't priced in the campaign's currency.
    public decimal? CreditPrice { get; set; }
    public decimal? PendingCost { get; set; }
    public decimal FunderAvailable { get; set; }
    public bool LowBudget { get; set; }
}

public sealed class RewardRedemptionDto
{
    public Guid Id { get; set; }
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string RewardEventName { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public Guid ConsumerId { get; set; }
    public string ConsumerEmail { get; set; } = string.Empty;
    public string ConsumerFullName { get; set; } = string.Empty;
    public decimal Points { get; set; }
    // Pending, Granted, Declined or Cancelled.
    public string Status { get; set; } = string.Empty;
    public string? DeclineReason { get; set; }
    public DateTime IssuedAt { get; set; }
    public Guid? TransactionId { get; set; }
    public DateTime? GrantedAt { get; set; }
}

// What the rule editor may offer -- straight from the API's condition catalogue.
public sealed class CampaignCatalogueDto
{
    public List<CampaignTriggerDefinitionDto> Triggers { get; set; } = [];
    public List<CampaignConditionFieldDto> Fields { get; set; } = [];
}

public sealed class CampaignTriggerDefinitionDto
{
    public string Trigger { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<string> Fields { get; set; } = [];
}

public sealed class CampaignConditionFieldDto
{
    public string Field { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    // Choice, Domain or DateTime.
    public string ValueKind { get; set; } = string.Empty;
    public List<CampaignConditionOperatorDto> Operators { get; set; } = [];
    public List<string> Options { get; set; } = [];
}

public sealed class CampaignConditionOperatorDto
{
    public string Operator { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool TakesManyValues { get; set; }
}

// What one "Process now" did.
public sealed class CampaignRunDto
{
    public int ClosedCampaigns { get; set; }
    public int DiscoveredEvents { get; set; }
    public int EvaluatedEvents { get; set; }
    public int IssuedRedemptions { get; set; }
    public int DeclinedRedemptions { get; set; }
    public int GrantedRedemptions { get; set; }
    public int PendingRedemptions { get; set; }
}

// ── Requests ────────────────────────────────────────────────────────────────

// Create (with Code) and update (Code ignored) share one shape.
public sealed class CampaignRequestDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    // UTC.
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public int? MaxRedemptions { get; set; }
}

// A rule is saved whole: its trigger, priority, conditions and reward events together.
public sealed class SaveCampaignRuleRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string TriggerType { get; set; } = string.Empty;
    public int Priority { get; set; } = 1;
    public List<CampaignConditionRequestDto> Conditions { get; set; } = [];
    public List<CampaignRewardEventRequestDto> RewardEvents { get; set; } = [];
}

public sealed class CampaignConditionRequestDto
{
    public string Field { get; set; } = string.Empty;
    public string Operator { get; set; } = string.Empty;
    public List<string> Values { get; set; } = [];
}

public sealed class CampaignRewardEventRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string RewardType { get; set; } = "GrantCredits";
    public decimal Points { get; set; }
    public bool OncePerConsumer { get; set; } = true;
}
