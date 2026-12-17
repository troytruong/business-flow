using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BudgetQueryHandlerErrorCodes
{
    InternalError = -1,
    NotFound = 1
}
