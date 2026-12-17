using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Transactions.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TransactionCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    NotFound,
    UpdateFailed,
    DeletionFailed
}
