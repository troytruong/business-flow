using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISRegistrationGroups.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISRegistrationGroupCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    UpdateFailed,
    DeletionFailed,
    NotFound
}
