using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FileQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    QueryExecutionFailed,
    NotFound
}
