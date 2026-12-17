using System.Text.Json.Serialization;

namespace CmsBlazor.BusinessCommands.BackOffice.Pages.Models.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum PageCommandHandlerErrorCodes
{
    InternalError = -1,
    ValidationFailed = 1,
    CreationFailed,
    UpdateFailed,
    DeletionFailed,
    NotFound
}