using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BudgetHistorySortByField
{
    Amount,
    CreatedDate,
    ModifiedDate
}
