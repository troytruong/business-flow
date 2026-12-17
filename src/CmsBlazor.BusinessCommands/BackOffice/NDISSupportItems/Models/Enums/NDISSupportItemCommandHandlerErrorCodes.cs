using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.NDISSupportItems.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NDISSupportItemCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    UpdateFailed,
    DeletionFailed,
    NotFound
}
