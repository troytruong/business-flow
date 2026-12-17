using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Models.Responses.DTOs;

// A campaign with its rules (each with its conditions and reward events) and where it stands.
public sealed class CampaignItemResult : BaseItemResult<CampaignItemResult>
{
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
    public CampaignStatus Status { get; set; }
    public List<CampaignRuleItemResult> Rules { get; set; } = [];
    public CampaignTotalsItemResult Totals { get; set; } = new();
}

public sealed class CampaignRuleItemResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CampaignTriggerType TriggerType { get; set; }
    public int Priority { get; set; }
    public List<CampaignRuleConditionItemResult> Conditions { get; set; } = [];
    public List<CampaignRewardEventItemResult> RewardEvents { get; set; } = [];
}

public sealed class CampaignRuleConditionItemResult
{
    public Guid Id { get; set; }
    public CampaignConditionField Field { get; set; }
    public CampaignConditionOperator Operator { get; set; }
    public List<string> Values { get; set; } = [];
}

public sealed class CampaignRewardEventItemResult
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public RewardType RewardType { get; set; }
    public decimal Points { get; set; }
    public bool OncePerConsumer { get; set; }
}

// Where a campaign stands: its redemptions by status, what's been paid, and whether the funder's
// budget can cover what's still owed at the current Credit price.
public sealed class CampaignTotalsItemResult
{
    public int Pending { get; set; }
    public int Granted { get; set; }
    public int Declined { get; set; }
    public int Cancelled { get; set; }
    public decimal PendingPoints { get; set; }
    public decimal GrantedPoints { get; set; }

    // What the Granted redemptions cost the funder, in the campaign's currency.
    public decimal AmountSpent { get; set; }

    // The Credit product's default variant's price per point in the campaign's currency right now;
    // null while it isn't priced in it (nothing can be paid out then).
    public decimal? CreditPrice { get; set; }

    // PendingPoints at CreditPrice.
    public decimal? PendingCost { get; set; }

    // The funder's available budget (Balance - Reserved) in the campaign's currency.
    public decimal FunderAvailable { get; set; }

    // Pending redemptions can't all be paid: no price, or the budget doesn't cover them.
    public bool LowBudget { get; set; }
}

// One reward redemption, as an admin sees it.
public sealed class RewardRedemptionItemResult : BaseItemResult<RewardRedemptionItemResult>
{
    public Guid CampaignId { get; set; }
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public Guid RewardEventId { get; set; }
    public string RewardEventName { get; set; } = string.Empty;
    public Guid TriggerEventId { get; set; }
    public CampaignTriggerType TriggerType { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid ConsumerId { get; set; }
    public string ConsumerEmail { get; set; } = string.Empty;
    public string ConsumerFullName { get; set; } = string.Empty;
    public decimal Points { get; set; }
    public RewardRedemptionStatus Status { get; set; }
    public string DeclineReason { get; set; }
    public DateTime IssuedAt { get; set; }
    public Guid? TransactionId { get; set; }
    public DateTime? GrantedAt { get; set; }
}

// What the rule editor may offer -- the registered triggers and CampaignConditionCatalogue's fields.
public sealed class CampaignCatalogueItemResult
{
    public List<CampaignTriggerDefinition> Triggers { get; set; } = [];
    public List<CampaignConditionFieldItemResult> Fields { get; set; } = [];
}

public sealed class CampaignConditionFieldItemResult
{
    public CampaignConditionField Field { get; set; }
    public string Name { get; set; } = string.Empty;
    public CampaignConditionValueKind ValueKind { get; set; }
    public List<CampaignConditionOperatorItemResult> Operators { get; set; } = [];
    public List<string> Options { get; set; } = [];
}

public sealed class CampaignConditionOperatorItemResult
{
    public CampaignConditionOperator Operator { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool TakesManyValues { get; set; }
}
