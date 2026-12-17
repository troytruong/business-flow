using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerCreditHistorySortByField
{
    Amount,
    CreatedDate,
    ModifiedDate
}
