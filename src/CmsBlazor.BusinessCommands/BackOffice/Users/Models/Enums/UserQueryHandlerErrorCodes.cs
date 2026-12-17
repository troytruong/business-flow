using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    QueryExecutionFailed,
    NotFound
}
