using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Consumers.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConsumerCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    NotFound,
    UpdateFailed,
    DeletionFailed
}
