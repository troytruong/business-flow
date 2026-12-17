using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISRegistrationGroupQueryHandlerErrorCodes
{
    InternalError = -1,
    InvalidSearchCriteria = 1,
    NotFound
}
