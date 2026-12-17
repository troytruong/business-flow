using System.Globalization;
using System.Text.Json;
using CmsBlazor.BusinessCommands.Extensions;
using CmsBlazor.Database.Cms.Enums;

namespace CmsBlazor.BusinessCommands.BackOffice.Campaigns.Engine;

// What campaign conditions read about one trigger event: a value per condition field, as text --
// each trigger supplies the fields it offers (see ICampaignTrigger.BuildFactsAsync), and the
// evaluator compares them by the field's value kind. Snapshotted onto the event as JSON when it's
// evaluated (CampaignTriggerEventEntity.Facts), so why a consumer did or didn't qualify stays
// auditable whatever later happens to their account. A field with no value is "not known".
public sealed class CampaignFacts
{
    private readonly Dictionary<CampaignConditionField, string> _values = [];

    public IReadOnlyDictionary<CampaignConditionField, string> Values => _values;

    // Null when the trigger didn't supply it.
    public string this[CampaignConditionField field] => _values.TryGetValue(field, out var value) ? value : null;

    public CampaignFacts Set(CampaignConditionField field, string value)
    {
        if (value != null)
        {
            _values[field] = value;
        }

        return this;
    }

    // Dates are kept as round-trip UTC text, what the evaluator parses.
    public CampaignFacts Set(CampaignConditionField field, DateTime value)
        => Set(field, value.AsUtc().ToString("O", CultureInfo.InvariantCulture));

    public string ToJson() => JsonSerializer.Serialize(_values.ToDictionary(v => v.Key.ToString(), v => v.Value));

    // Field names compare case-insensitively, so snapshots written before facts were keyed by field
    // ({"consumerRole": ...}) still read.
    public static CampaignFacts FromJson(string json)
    {
        var facts = new CampaignFacts();
        if (string.IsNullOrWhiteSpace(json))
        {
            return facts;
        }

        using var document = JsonDocument.Parse(json);
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (Enum.TryParse<CampaignConditionField>(property.Name, ignoreCase: true, out var field)
                && property.Value.ValueKind == JsonValueKind.String)
            {
                facts.Set(field, property.Value.GetString());
            }
        }

        return facts;
    }

    // "Casey@Example.ORG" -> "example.org"; null when there's no domain part.
    public static string DomainOf(string email)
    {
        var at = (email ?? string.Empty).LastIndexOf('@');
        return at < 0 || at == email.Length - 1 ? null : email[(at + 1)..].Trim().ToLowerInvariant();
    }

    // How emails are compared and stored on redemptions: trimmed, lower-cased.
    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}
