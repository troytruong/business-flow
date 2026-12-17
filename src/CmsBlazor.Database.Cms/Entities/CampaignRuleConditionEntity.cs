using CmsBlazor.Core.Abstracts;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.Database.Cms.Entities;

// One condition of a rule: Field Operator Value(s), from the fixed CampaignConditionCatalogue --
// never a free-form expression. Value is a JSON array of strings, validated and normalised when the
// rule is saved (canonical role names, lower-case domains, round-trip UTC dates).
public class CampaignRuleConditionEntity : BaseEntity
{
    public Guid RuleId { get; set; }
    public CampaignRuleEntity Rule { get; set; }

    public CampaignConditionField Field { get; set; }
    public CampaignConditionOperator Operator { get; set; }
    public string Value { get; set; } = "[]";
}
