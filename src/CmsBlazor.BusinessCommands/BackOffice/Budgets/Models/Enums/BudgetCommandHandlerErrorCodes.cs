using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Budgets.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BudgetCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
