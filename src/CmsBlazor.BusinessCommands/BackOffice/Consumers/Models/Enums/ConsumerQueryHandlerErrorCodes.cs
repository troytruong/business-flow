using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    QueryExecutionFailed,
    NotFound
}
