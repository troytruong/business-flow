using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Users.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    UpdateFailed,
    DeletionFailed,
    NotFound,
    RoleNotFound,
    RoleAssignmentFailed,
    RoleRemovalFailed
}
