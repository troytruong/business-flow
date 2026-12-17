using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerConsentHistorySortByField
{
    InteractionDate,
    CreatedDate,
    ModifiedDate
}
