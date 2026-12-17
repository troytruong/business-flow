using System.Globalization;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// One condition as the evaluator sees it: values already normalised by CampaignConditionCatalogue.
public sealed record CampaignCondition(CampaignConditionField Field, CampaignConditionOperator Operator, IReadOnlyList<string> Values);

// Whether a rule's conditions hold for one trigger event's facts. Pure: no database, no clock -- so
// every value kind and operator can be tested exhaustively. It knows nothing of triggers or fields
// beyond each field's VALUE KIND (CampaignConditionCatalogue), so a new field needs no change here.
// A rule's conditions combine with AND; a rule with none matches every event it reacts to.
public static class CampaignConditionEvaluator
{
    public static bool AllHold(IEnumerable<CampaignCondition> conditions, CampaignFacts facts)
        => conditions.All(c => Holds(c, facts));

    public static bool Holds(CampaignCondition condition, CampaignFacts facts)
    {
        if (!CampaignConditionCatalogue.Fields.TryGetValue(condition.Field, out var definition))
        {
            return false;
        }

        var fact = facts[condition.Field];
        return definition.ValueKind switch
        {
            CampaignConditionValueKind.Choice or CampaignConditionValueKind.Domain => CompareText(condition, fact),
            CampaignConditionValueKind.DateTime => CompareDate(condition, fact),
            _ => false
        };
    }

    // Values and facts are canonical (role names as declared, domains lower-cased), so ordinal
    // equality is exact. An unknown fact matches no "is"/"is any of" and every "is not"/"is none of".
    private static bool CompareText(CampaignCondition condition, string fact)
    {
        var equalsAny = fact != null && condition.Values.Any(v => string.Equals(v, fact, StringComparison.Ordinal));
        return condition.Operator switch
        {
            CampaignConditionOperator.Is or CampaignConditionOperator.IsAnyOf => equalsAny,
            CampaignConditionOperator.IsNot or CampaignConditionOperator.IsNoneOf => !equalsAny,
            _ => false
        };
    }

    // Before is strictly earlier; After is at or after -- so "before X" and "after X" split every
    // moment between them, with X itself on the "after" side. An unknown fact matches neither.
    private static bool CompareDate(CampaignCondition condition, string fact)
    {
        if (condition.Values.Count != 1
            || !TryParseUtc(condition.Values[0], out var boundary)
            || !TryParseUtc(fact, out var at))
        {
            return false;
        }

        return condition.Operator switch
        {
            CampaignConditionOperator.Before => at < boundary,
            CampaignConditionOperator.After => at >= boundary,
            _ => false
        };
    }

    private static bool TryParseUtc(string value, out DateTime at)
        => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out at);
}
