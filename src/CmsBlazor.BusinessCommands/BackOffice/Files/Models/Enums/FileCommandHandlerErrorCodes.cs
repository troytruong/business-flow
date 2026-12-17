using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Files.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FileCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    DeletionFailed,
    NotFound
}
