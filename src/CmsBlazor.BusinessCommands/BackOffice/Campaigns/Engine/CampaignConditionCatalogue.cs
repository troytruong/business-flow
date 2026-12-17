using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using CmsBlazor.BusinessCommands.BackOffice.Campaigns.Triggers;
using CmsBlazor.Database.Cms.Enums;
using CmsBlazor.PublicSite.Security.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// How a condition's value is entered and checked.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignConditionValueKind
{
    // One of a fixed list (Options).
    Choice,

    // An email domain such as example.org.
    Domain,

    // A date and time, stored and compared in UTC.
    DateTime
}

public sealed record CampaignConditionFieldDefinition(
    CampaignConditionField Field,
    string Name,
    CampaignConditionValueKind ValueKind,
    IReadOnlyList<CampaignConditionOperator> Operators,
    IReadOnlyList<string> Options);

// THE single definition of every condition FIELD -- shared by the triggers that offer it: its value
// kind, the operators it accepts and what values are valid. Which fields a trigger offers is the
// trigger's own (ICampaignTrigger.Definition). Saving a rule validates against both (an unknown
// combination is a 400), the evaluator compares by the field's value kind, and the BackOffice rule
// editor is built from them (GET /api/campaigns/v1/catalogue) -- so none of the three can drift.
// Conditions are never free-form expressions.
public static class CampaignConditionCatalogue
{
    private const int MaxValueJsonLength = 2048;

    public static IReadOnlyDictionary<CampaignConditionField, CampaignConditionFieldDefinition> Fields { get; } =
        new Dictionary<CampaignConditionField, CampaignConditionFieldDefinition>
        {
            [CampaignConditionField.ConsumerRole] = new(
                CampaignConditionField.ConsumerRole,
                "Consumer role",
                CampaignConditionValueKind.Choice,
                [CampaignConditionOperator.Is, CampaignConditionOperator.IsNot, CampaignConditionOperator.IsAnyOf, CampaignConditionOperator.IsNoneOf],
                Enum.GetNames<ConsumerRoles>()),
            [CampaignConditionField.EmailDomain] = new(
                CampaignConditionField.EmailDomain,
                "Email domain",
                CampaignConditionValueKind.Domain,
                [CampaignConditionOperator.Is, CampaignConditionOperator.IsAnyOf, CampaignConditionOperator.IsNoneOf],
                []),
            [CampaignConditionField.OccurredAt] = new(
                CampaignConditionField.OccurredAt,
                "When it happened (UTC)",
                CampaignConditionValueKind.DateTime,
                [CampaignConditionOperator.Before, CampaignConditionOperator.After],
                [])
        };

    // IsAnyOf/IsNoneOf take one or more values; every other operator exactly one.
    public static bool TakesManyValues(CampaignConditionOperator op)
        => op is CampaignConditionOperator.IsAnyOf or CampaignConditionOperator.IsNoneOf;

    public static string OperatorName(CampaignConditionOperator op) => op switch
    {
        CampaignConditionOperator.Is => "is",
        CampaignConditionOperator.IsNot => "is not",
        CampaignConditionOperator.IsAnyOf => "is any of",
        CampaignConditionOperator.IsNoneOf => "is none of",
        CampaignConditionOperator.Before => "before",
        CampaignConditionOperator.After => "at or after",
        _ => op.ToString()
    };

    // Validates one condition of a rule reacting to `trigger`, and normalises its values (canonical
    // role names, lower-case domains, round-trip UTC dates, duplicates dropped). Null when valid.
    public static string TryNormalize(
        CampaignTriggerDefinition trigger,
        CampaignConditionField field,
        CampaignConditionOperator op,
        IReadOnlyList<string> values,
        out List<string> normalized)
    {
        normalized = [];

        if (!trigger.Fields.Contains(field) || !Fields.TryGetValue(field, out var definition))
        {
            return $"A rule reacting to {trigger.Trigger} can't test {field}.";
        }

        if (!definition.Operators.Contains(op))
        {
            return $"{definition.Name} can't be compared with \"{OperatorName(op)}\".";
        }

        var raw = (values ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).ToList();
        if (raw.Count == 0 || (!TakesManyValues(op) && raw.Count != 1))
        {
            return TakesManyValues(op)
                ? $"{definition.Name} \"{OperatorName(op)}\" needs at least one value."
                : $"{definition.Name} \"{OperatorName(op)}\" needs exactly one value.";
        }

        foreach (var value in raw)
        {
            var (ok, canonical) = definition.ValueKind switch
            {
                CampaignConditionValueKind.Choice => definition.Options.FirstOrDefault(o => string.Equals(o, value, StringComparison.OrdinalIgnoreCase)) is { } option
                    ? (true, option)
                    : (false, null),
                CampaignConditionValueKind.Domain => NormalizeDomain(value) is { } domain ? (true, domain) : (false, null),
                CampaignConditionValueKind.DateTime => DateTime.TryParse(value, CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at)
                    ? (true, at.ToString("O", CultureInfo.InvariantCulture))
                    : (false, null),
                _ => (false, null)
            };

            if (!ok)
            {
                return definition.ValueKind switch
                {
                    CampaignConditionValueKind.Choice => $"\"{value}\" isn't a valid {definition.Name.ToLowerInvariant()} -- choose from {string.Join(", ", definition.Options)}.",
                    CampaignConditionValueKind.Domain => $"\"{value}\" isn't an email domain such as example.org.",
                    _ => $"\"{value}\" isn't a date and time."
                };
            }

            if (!normalized.Contains(canonical))
            {
                normalized.Add(canonical);
            }
        }

        return Serialize(normalized).Length > MaxValueJsonLength
            ? $"{definition.Name} has too many values."
            : null;
    }

    public static string Serialize(IReadOnlyList<string> values) => JsonSerializer.Serialize(values);

    public static List<string> Deserialize(string json)
        => string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<string>>(json) ?? [];

    // "@Example.ORG " -> "example.org"; null when it isn't shaped like a domain.
    private static string NormalizeDomain(string value)
    {
        var domain = value.Trim().TrimStart('@').ToLowerInvariant();
        return domain.Length is > 0 and <= 253
            && domain.Contains('.')
            && !domain.StartsWith('.') && !domain.EndsWith('.')
            && !domain.Any(c => char.IsWhiteSpace(c) || c == '@')
            ? domain
            : null;
    }
}
