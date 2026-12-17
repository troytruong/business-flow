using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionQueryHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    NotFound
}
